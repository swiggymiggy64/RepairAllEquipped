using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.Repairing;
using EFT.Trading;
using EFT.UI;

namespace RepairAllEquipped
{
    /// <summary>
    /// Works out what needs repairing, who should repair it, and pays for it - using the game's own
    /// repair strategies, so prices and results match the trader repair screen.
    /// </summary>
    public static class RepairAllService
    {
        private class RepairJob
        {
            public Item Item;
            public IRepairStrategy Strategy;
            public Trader Trader;
            public float Amount;
            public int Price;
        }

        public static RepairController GetRepairController()
        {
            return ItemUiContext.Instance?.Session?.RepairController;
        }

        public static List<Trader> GetRepairTraders()
        {
            return GetRepairController()?.TraderRepairers?.Where(t => t != null).ToList() ?? new List<Trader>();
        }

        /// <summary>
        /// Turns the Trader setting into a trader ID. A blank setting means the first repair trader.
        /// Accepts an ID or a localized name; unknown values are returned as-is.
        /// Returns null only when the setting is blank and no repair traders are available.
        /// </summary>
        public static string ResolveTraderId(string setting)
        {
            List<Trader> traders = GetRepairTraders();
            if (string.IsNullOrWhiteSpace(setting))
            {
                return traders.FirstOrDefault()?.Id;
            }

            string value = setting.Trim();
            Trader match = traders.FirstOrDefault(t => t.Id == value)
                ?? traders.FirstOrDefault(t => string.Equals(t.LocalizedName, value, StringComparison.OrdinalIgnoreCase));
            return match?.Id ?? value;
        }

        public static async Task Run(InventoryEquipment equipment, Profile profile)
        {
            ItemUiContext uiContext = ItemUiContext.Instance;
            RepairController repairController = GetRepairController();
            if (uiContext == null || repairController == null)
            {
                NotificationManager.DisplayWarningNotification($"{Plugin.PluginName}: repairs aren't available right now.");
                return;
            }

            List<RepairJob> jobs = PlanRepairs(equipment, repairController);
            if (jobs.Count == 0)
            {
                NotificationManager.DisplayMessageNotification($"{Plugin.PluginName}: nothing needs repairing.");
                return;
            }

            int totalPrice = jobs.Sum(j => j.Price);
            int stashRubles = GetStashRubles(profile);
            if (totalPrice > stashRubles)
            {
                uiContext.ShowMessageWindow(
                    $"Repairing everything costs ₽{totalPrice:N0}, but you only have ₽{stashRubles:N0} in your stash.",
                    null, () => { }, Plugin.PluginName);
                return;
            }

            if (Plugin.AskBeforeRepairing.Value)
            {
                bool confirmed = await uiContext.ShowMessageWindow(BuildSummary(jobs, totalPrice), null, () => { }, Plugin.PluginName).WindowResult;
                if (!confirmed)
                {
                    return;
                }
            }

            int repaired = 0;
            int spent = 0;
            var failures = new List<string>();
            foreach (RepairJob job in jobs)
            {
                job.Strategy.CurrentRepairer = job.Trader;
                IResult result = await job.Strategy.RepairItem(job.Amount, null);
                if (result.Succeed)
                {
                    repaired++;
                    spent += job.Price;
                    continue;
                }

                failures.Add(ItemName(job.Item) + ": " + result.Error);
                Plugin.Log.LogWarning($"Repair of {job.Item.TemplateId} ({job.Item.Id}) by {job.Trader.Id} failed: {result.Error}");
            }

            if (repaired > 0)
            {
                Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.RepairComplete);
                NotificationManager.DisplayMessageNotification(
                    $"Repaired {repaired} item{(repaired == 1 ? "" : "s")} for ₽{spent:N0}.");
            }

            if (failures.Count > 0)
            {
                uiContext.ShowMessageWindow("Some items could not be repaired:\n\n" + string.Join("\n", failures),
                    null, () => { }, Plugin.PluginName);
            }
        }

        /// <summary>
        /// One job per repairable item in an equipment slot. For each item, uses the chosen trader
        /// if they can repair it, otherwise the cheapest trader that can.
        /// </summary>
        private static List<RepairJob> PlanRepairs(InventoryEquipment equipment, RepairController repairController)
        {
            var jobs = new List<RepairJob>();
            string preferredTraderId = ResolveTraderId(Plugin.Trader.Value);

            foreach (Slot slot in equipment.Slots)
            {
                Item item = slot.ContainedItem;
                if (item == null || !IsRepairable(item))
                {
                    continue;
                }

                IRepairStrategy strategy = item.GetItemComponent<ArmorHolderComponent>() != null
                    ? new ArmorRepairStrategy(item, repairController)
                    : (IRepairStrategy)new DefaultRepairStrategy(item, repairController);

                RepairJob cheapest = null;
                RepairJob preferred = null;
                foreach (Trader trader in strategy.Repairers.OfType<Trader>())
                {
                    // The strategy prices and limits repairs for its current repairer.
                    strategy.CurrentRepairer = trader;
                    if (!strategy.CanRepair(trader, trader.Targets))
                    {
                        continue;
                    }

                    float amount = strategy.HowMuchRepairScoresCanAccept();
                    if (amount <= 0f || amount / strategy.TemplateDurability() < 0.001f)
                    {
                        continue; // already (practically) at full durability
                    }

                    var job = new RepairJob
                    {
                        Item = item,
                        Strategy = strategy,
                        Trader = trader,
                        Amount = amount,
                        Price = strategy.GetCurrencyPrice(amount)
                    };

                    if (cheapest == null || job.Price < cheapest.Price)
                    {
                        cheapest = job;
                    }
                    if (preferredTraderId != null && trader.Id == preferredTraderId)
                    {
                        preferred = job;
                    }
                }

                RepairJob chosen = preferred ?? cheapest;
                if (chosen != null)
                {
                    jobs.Add(chosen);
                }
            }

            return jobs;
        }

        private static bool IsRepairable(Item item)
        {
            if (item.GetItemComponent<RepairableComponent>() != null)
            {
                return true;
            }

            // Plate carriers etc. - repairable through their armour plates.
            return item.GetItemComponent<ArmorHolderComponent>()?.ArmorPlates.Any() ?? false;
        }

        private static int GetStashRubles(Profile profile)
        {
            Stash stash = profile?.Inventory?.Stash;
            if (stash == null)
            {
                return 0;
            }

            return InventoryExtension.GetMoneySums(stash.Grid.ContainedItems.Keys).TryGetValue(ECurrencyType.RUB, out int rubles)
                ? rubles
                : 0;
        }

        private static string BuildSummary(List<RepairJob> jobs, int totalPrice)
        {
            var sb = new StringBuilder();
            foreach (RepairJob job in jobs)
            {
                sb.AppendLine($"{ItemName(job.Item)}  ({job.Trader.LocalizedName})  ₽{job.Price:N0}");
            }
            sb.AppendLine();
            sb.Append($"Repair {jobs.Count} item{(jobs.Count == 1 ? "" : "s")} for ₽{totalPrice:N0}?");
            return sb.ToString();
        }

        private static string ItemName(Item item)
        {
            return item.ShortName.Localized();
        }
    }
}
