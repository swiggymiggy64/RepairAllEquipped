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
using SPTushonka.Reflection.Il2Cpp;

namespace RepairAllEquipped
{
    /// <summary>
    /// Works out what needs repairing, who or which kit should repair it, and pays for it - using the
    /// game's own repair strategies, so prices, kit points and results match the trader repair screen.
    /// </summary>
    public static class RepairAllService
    {
        // Rich-text colours for the message windows: the game's gold highlight, muted text and a warning orange.
        private const string HeadingColour = "#e3c778";
        private const string MutedColour = "#9a9992";
        private const string WarningColour = "#e8a35a";

        // Kit points are floats; anything below this is treated as empty.
        private const float PointsEpsilon = 0.05f;

        private class RepairJob
        {
            public Item Item;
            public IRepairStrategy Strategy;
            public float Amount;

            // Trader repair
            public Trader Trader;
            public int Price;

            // Kit repair: always exactly one kit, see KitShortfall.
            public RepairKit Kit;
            public string KitName;
            public float Points;
            public bool Partial;

            // Trader repair that finishes an item after its kit repair. Amount and price are
            // recalculated when it runs, because the kit repair lowers the item's max durability.
            public bool AfterKit;
        }

        private class RepairPlan
        {
            public readonly List<RepairJob> Jobs = new List<RepairJob>();
            public readonly List<string> Warnings = new List<string>();
            public readonly Dictionary<RepairKit, float> KitStart = new Dictionary<RepairKit, float>();
            public readonly Dictionary<RepairKit, float> KitLeft = new Dictionary<RepairKit, float>();
            public readonly Dictionary<RepairKit, string> KitNames = new Dictionary<RepairKit, string>();

            public IEnumerable<RepairJob> KitJobs => Jobs.Where(j => j.Kit != null);
            public IEnumerable<RepairJob> TraderJobs => Jobs.Where(j => j.Kit == null);
            public int ItemCount => Jobs.Select(j => j.Item).Distinct().Count();
            public int TotalPrice => TraderJobs.Sum(j => j.Price);
            public float TotalPoints => KitJobs.Sum(j => j.Points);

            public float PointsLeft(RepairKit kit)
            {
                return KitLeft.TryGetValue(kit, out float left) ? left : kit.Resource;
            }

            public void UsePoints(RepairKit kit, string kitName, float points)
            {
                if (!KitStart.ContainsKey(kit))
                {
                    KitStart[kit] = kit.Resource;
                    KitNames[kit] = kitName;
                }
                KitLeft[kit] = Math.Max(0f, PointsLeft(kit) - points);
            }
        }

        /// <summary>A kit that could repair an item, with what it would cost.</summary>
        private class KitOption
        {
            public RepairKitsCollection Kits;
            public RepairKit Kit;
            public float Amount;
            public float Points;
            public float Left;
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

        /// <summary>Explains what REPAIR ALL will do with the current KITS, trader and shortfall settings.</summary>
        public static string DescribeRepairButton()
        {
            string traderId = ResolveTraderId(Plugin.Trader.Value);
            string trader = GetRepairTraders().FirstOrDefault(t => t.Id == traderId)?.LocalizedName ?? "the chosen trader";

            if (!Plugin.UseRepairKits.Value)
            {
                return $"Repairs everything you have equipped, using {trader}.\n" +
                       Muted("Tick KITS to use your repair kits first.");
            }

            string shortfall;
            switch (Plugin.KitShortfall.Value)
            {
                case KitShortfall.KitThenTrader:
                    shortfall = $"a kit repairs part and {trader} the rest";
                    break;
                case KitShortfall.KitOnly:
                    shortfall = "a kit repairs part and the rest is left";
                    break;
                default:
                    shortfall = $"{trader} repairs the whole item";
                    break;
            }

            return "Repairs everything you have equipped with your repair kits first, one kit per item.\n" +
                   $"Anything kits can't repair goes to {trader}.\n" +
                   Muted($"When no kit has enough points, {shortfall} (change this in F12).");
        }

        /// <summary>Points left in the stash's usable kits (not locked, examined, not empty), per kit type.</summary>
        public static string DescribeStashKits()
        {
            RepairController repairController = GetRepairController();
            if (repairController == null)
            {
                return "Repair kits aren't available right now.";
            }

            List<RepairKitsCollection> kitTypes = repairController.FormRepairKitsCollection(_ => true).ToList();
            if (kitTypes.Count == 0)
            {
                return "No repair kits in your stash.";
            }

            var sb = new StringBuilder();
            foreach (RepairKitsCollection kits in kitTypes)
            {
                int count = kits._repairKits.Count;
                sb.AppendLine($"{kits.LocalizedName}: {FormatPoints(kits.GetRepairPoints())} pts ({count} kit{(count == 1 ? "" : "s")})");
            }
            sb.Append($"<color={MutedColour}>Locked kits are not used.</color>");
            return sb.ToString();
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

            RepairPlan plan = PlanRepairs(equipment, repairController, Plugin.UseRepairKits.Value);
            if (plan.Jobs.Count == 0)
            {
                if (plan.Warnings.Count > 0)
                {
                    uiContext.ShowMessageWindow(string.Join("\n", plan.Warnings), null, () => { }, Plugin.PluginName);
                }
                else
                {
                    NotificationManager.DisplayMessageNotification($"{Plugin.PluginName}: nothing needs repairing.");
                }
                return;
            }

            int totalPrice = plan.TotalPrice;
            int stashRubles = GetStashRubles(profile);
            if (totalPrice > stashRubles)
            {
                uiContext.ShowMessageWindow(
                    $"Repairing everything costs ₽{totalPrice:N0}, but you only have ₽{stashRubles:N0} in your stash.",
                    null, () => { }, Plugin.PluginName);
                return;
            }

            string question = null;
            if (Plugin.AskBeforeRepairing.Value)
            {
                question = BuildSummary(plan);
            }
            else if (plan.Warnings.Count > 0)
            {
                // One-click mode still stops to say the kits didn't cover everything.
                question = BuildWarningPopup(plan);
            }

            if (question != null)
            {
                bool confirmed = await uiContext.ShowMessageWindow(question, null, () => { }, Plugin.PluginName).WindowResult.AsManaged();
                if (!confirmed)
                {
                    return;
                }
            }

            // The game raises this event after every kit repair without a null check, and only its own repair
            // window subscribes to it. Without a subscriber the first kit repair throws and ends the run.
            // Keep one Il2Cpp delegate: converting the lambda twice would make remove miss it.
            Il2CppSystem.Action keepAlive = (Action)(() => { });
            repairController.add_OnSuccessfulRepairChangedEvent(keepAlive);
            try
            {
                await Execute(plan, repairController, uiContext);
            }
            finally
            {
                repairController.remove_OnSuccessfulRepairChangedEvent(keepAlive);
            }
        }

        private static async Task Execute(RepairPlan plan, RepairController repairController, ItemUiContext uiContext)
        {
            var repairedItems = new HashSet<Item>();
            var failedItems = new HashSet<Item>();
            int spent = 0;
            float pointsUsed = 0f;
            var failures = new List<string>();

            foreach (RepairJob job in plan.Jobs)
            {
                if (failedItems.Contains(job.Item))
                {
                    continue; // its kit repair failed, so don't finish it with a trader
                }

                IRepairStrategy strategy = job.Strategy;
                float amount = job.Amount;
                int price = job.Price;

                if (job.AfterKit)
                {
                    strategy = CreateStrategy(job.Item, repairController);
                    strategy.CurrentRepairer = job.Trader;
                    amount = strategy.HowMuchRepairScoresCanAccept();
                    if (!NeedsRepair(strategy, amount))
                    {
                        continue;
                    }
                    price = strategy.GetCurrencyPrice(amount);
                }
                else if (job.Kit != null)
                {
                    // A collection holding only this kit, so the repair can't spill into another kit.
                    strategy.CurrentRepairer = repairController.CreateRepairKitsCollection(job.Kit);
                }
                else
                {
                    strategy.CurrentRepairer = job.Trader;
                }

                IResult result = await strategy.RepairItem(amount, null).AsManaged();
                if (result.Succeed)
                {
                    repairedItems.Add(job.Item);
                    if (job.Kit != null)
                    {
                        pointsUsed += job.Points;
                    }
                    else
                    {
                        spent += price;
                    }
                    continue;
                }

                failedItems.Add(job.Item);
                failures.Add(ItemName(job.Item) + ": " + result.Error);
                string by = job.Kit != null ? job.KitName : job.Trader.Id;
                Plugin.Log.LogWarning($"Repair of {job.Item.TemplateId} ({job.Item.Id}) by {by} failed: {result.Error}");
            }

            if (repairedItems.Count > 0)
            {
                Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.RepairComplete);
                var paid = new List<string>();
                if (spent > 0 || pointsUsed <= 0f)
                {
                    paid.Add($"₽{spent:N0}");
                }
                if (pointsUsed > 0f)
                {
                    paid.Add($"{FormatPoints(pointsUsed)} kit points");
                }
                NotificationManager.DisplayMessageNotification(
                    $"Repaired {repairedItems.Count} item{(repairedItems.Count == 1 ? "" : "s")} for {string.Join(" and ", paid)}.");
            }

            if (failures.Count > 0)
            {
                uiContext.ShowMessageWindow("Some items could not be repaired:\n\n" + string.Join("\n", failures),
                    null, () => { }, Plugin.PluginName);
            }
        }

        /// <summary>
        /// One or two jobs per repairable item in an equipment slot. With kits on, an item is repaired by
        /// the emptiest kit that can repair it fully; otherwise, and for items kits can't repair, by the
        /// chosen trader if they can, else the cheapest trader that can.
        /// </summary>
        private static RepairPlan PlanRepairs(InventoryEquipment equipment, RepairController repairController, bool useKits)
        {
            var plan = new RepairPlan();
            string preferredTraderId = ResolveTraderId(Plugin.Trader.Value);

            foreach (Slot slot in equipment.Slots)
            {
                Item item = slot.ContainedItem;
                if (item == null || !IsRepairable(item))
                {
                    continue;
                }

                IRepairStrategy strategy = CreateStrategy(item, repairController);
                if (useKits && TryPlanKitRepair(item, strategy, preferredTraderId, plan))
                {
                    continue;
                }

                RepairJob traderJob = PlanTraderRepair(item, strategy, preferredTraderId);
                if (traderJob != null)
                {
                    plan.Jobs.Add(traderJob);
                }
            }

            return plan;
        }

        /// <summary>
        /// Plans the item's repair when kits can take part. Returns false to leave the item to the
        /// traders as usual (no suitable kit, kit repairs not unlocked, or the item is broken).
        /// </summary>
        private static bool TryPlanKitRepair(Item item, IRepairStrategy strategy, string preferredTraderId, RepairPlan plan)
        {
            if (strategy.RepairKitsCollections == null || strategy.RepairKitsCollections.Count == 0
                || strategy.IsNoCorrespondingArea() || strategy.BrokenItemError())
            {
                return false;
            }

            KitOption best = null;     // emptiest kit that covers the whole repair
            KitOption largest = null;  // fullest kit, for a partial repair
            bool kitCanRepair = false;
            foreach (RepairKitsCollection kits in strategy.RepairKitsCollections)
            {
                strategy.CurrentRepairer = kits;
                if (!strategy.CanRepair(kits, kits.Targets))
                {
                    continue;
                }

                float amount = strategy.HowMuchRepairScoresCanAccept();
                if (!NeedsRepair(strategy, amount))
                {
                    continue;
                }

                kitCanRepair = true;
                float points = (float)strategy.GetRepairPrice(amount, kits);
                foreach (RepairKit kit in kits._repairKits)
                {
                    float left = plan.PointsLeft(kit);
                    if (left <= PointsEpsilon)
                    {
                        continue;
                    }

                    var option = new KitOption { Kits = kits, Kit = kit, Amount = amount, Points = points, Left = left };
                    if (left >= points && (best == null || left < best.Left))
                    {
                        best = option;
                    }
                    if (largest == null || left > largest.Left)
                    {
                        largest = option;
                    }
                }
            }

            if (best != null)
            {
                AddKitJob(plan, item, strategy, best, best.Amount, best.Points, partial: false);
                return true;
            }

            if (!kitCanRepair)
            {
                return false;
            }

            string name = ItemName(item);
            if (largest == null && Plugin.KitShortfall.Value == KitShortfall.KitOnly)
            {
                // Earlier items in this run used up the kits that fit this one.
                plan.Warnings.Add($"Your kits have no points left for {name}, so it won't be repaired.");
                return true;
            }

            if (largest == null || Plugin.KitShortfall.Value == KitShortfall.TraderRepairsWholeItem)
            {
                string reason = largest == null ? $"Your kits have no points left for {name}" : $"No kit has enough points for {name}";
                RepairJob traderJob = PlanTraderRepair(item, strategy, preferredTraderId);
                if (traderJob == null)
                {
                    plan.Warnings.Add($"{reason}, and no trader can repair it.");
                    return true;
                }

                plan.Jobs.Add(traderJob);
                plan.Warnings.Add($"{reason}, so {traderJob.Trader.LocalizedName} repairs it.");
                return true;
            }

            // Partial repair with the fullest kit: as much as its points pay for.
            strategy.CurrentRepairer = largest.Kits;
            float partialAmount = AmountForPoints(strategy, largest.Kits, largest.Amount, largest.Left);
            if (partialAmount <= 0f)
            {
                return false;
            }
            float partialPoints = (float)strategy.GetRepairPrice(partialAmount, largest.Kits);
            string kitName = largest.Kits.LocalizedName;

            if (Plugin.KitShortfall.Value == KitShortfall.KitOnly)
            {
                AddKitJob(plan, item, strategy, largest, partialAmount, partialPoints, partial: true);
                plan.Warnings.Add($"Not enough kit points for {name}: it will only be partly repaired.");
                return true;
            }

            // KitThenTrader: estimate the trader's share now; it is recalculated after the kit repair.
            RepairJob finish = PlanTraderRepair(item, CreateStrategy(item, GetRepairController()), preferredTraderId);
            AddKitJob(plan, item, strategy, largest, partialAmount, partialPoints, partial: finish == null);
            if (finish == null)
            {
                plan.Warnings.Add($"Not enough kit points for {name}, and no trader can finish it: it will only be partly repaired.");
                return true;
            }

            finish.Strategy.CurrentRepairer = finish.Trader;
            finish.Amount = Math.Max(0f, finish.Amount - partialAmount);
            finish.Price = finish.Strategy.GetCurrencyPrice(finish.Amount);
            finish.AfterKit = true;
            plan.Jobs.Add(finish);
            plan.Warnings.Add($"Not enough kit points for {name}: the {kitName} repairs part and {finish.Trader.LocalizedName} the rest.");
            return true;
        }

        private static void AddKitJob(RepairPlan plan, Item item, IRepairStrategy strategy, KitOption option,
            float amount, float points, bool partial)
        {
            plan.Jobs.Add(new RepairJob
            {
                Item = item,
                Strategy = strategy,
                Amount = amount,
                Kit = option.Kit,
                KitName = option.Kits.LocalizedName,
                Points = points,
                Partial = partial
            });
            plan.UsePoints(option.Kit, option.Kits.LocalizedName, points);
        }

        /// <summary>The largest repair amount whose kit-point cost fits in <paramref name="points"/>.</summary>
        private static float AmountForPoints(IRepairStrategy strategy, RepairKitsCollection kits, float maxAmount, float points)
        {
            float low = 0f;
            float high = maxAmount;
            for (int i = 0; i < 24; i++)
            {
                float mid = (low + high) / 2f;
                if (strategy.GetRepairPrice(mid, kits) <= points - 0.01f)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }
            return NeedsRepair(strategy, low) ? low : 0f;
        }

        /// <summary>Uses the chosen trader if they can repair the item, otherwise the cheapest trader that can.</summary>
        private static RepairJob PlanTraderRepair(Item item, IRepairStrategy strategy, string preferredTraderId)
        {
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
                if (!NeedsRepair(strategy, amount))
                {
                    continue;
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

            return preferred ?? cheapest;
        }

        private static IRepairStrategy CreateStrategy(Item item, RepairController repairController)
        {
            return item.GetItemComponent<ArmorHolderComponent>() != null
                ? new ArmorRepairStrategy(item, repairController)
                : (IRepairStrategy)new DefaultRepairStrategy(item, repairController);
        }

        /// <summary>False when the item is already (practically) at full durability.</summary>
        private static bool NeedsRepair(IRepairStrategy strategy, float amount)
        {
            return amount > 0f && amount / strategy.TemplateDurability() >= 0.001f;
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

            // GetMoneySums only counts the items it is given, so include what is inside money cases and other containers.
            return InventoryExtension.GetMoneySums(stash.GetAllItems()).TryGetValue(ECurrencyType.RUB, out int rubles)
                ? rubles
                : 0;
        }

        private static string BuildSummary(RepairPlan plan)
        {
            List<RepairJob> kitJobs = plan.KitJobs.ToList();
            int items = plan.ItemCount;
            string itemsText = $"{items} item{(items == 1 ? "" : "s")}";

            var sb = new StringBuilder();
            if (kitJobs.Count == 0 && plan.Warnings.Count == 0)
            {
                // No kits involved: the same list as before kits were supported.
                foreach (RepairJob job in plan.Jobs)
                {
                    sb.AppendLine($"{ItemName(job.Item)}  ({job.Trader.LocalizedName})  ₽{job.Price:N0}");
                }
                sb.AppendLine();
                sb.Append($"Repair {itemsText} for ₽{plan.TotalPrice:N0}?");
                return sb.ToString();
            }

            if (kitJobs.Count > 0)
            {
                sb.AppendLine(Heading("REPAIR KITS"));
                foreach (RepairJob job in kitJobs)
                {
                    sb.AppendLine($"{ItemName(job.Item)}  ({job.KitName})  {FormatPoints(job.Points)} pts{(job.Partial ? ", partly" : "")}");
                }
                sb.AppendLine(Muted($"Kits total: {FormatPoints(plan.TotalPoints)} pts"));
            }

            List<RepairJob> traderJobs = plan.TraderJobs.ToList();
            if (traderJobs.Count > 0)
            {
                if (kitJobs.Count > 0)
                {
                    sb.AppendLine();
                }
                sb.AppendLine(Heading("TRADERS"));
                foreach (RepairJob job in traderJobs)
                {
                    string price = job.AfterKit ? $"about ₽{job.Price:N0}" : $"₽{job.Price:N0}";
                    sb.AppendLine($"{ItemName(job.Item)}{(job.AfterKit ? ", the rest" : "")}  ({job.Trader.LocalizedName})  {price}");
                }
                sb.AppendLine(Muted($"Traders total: ₽{plan.TotalPrice:N0}"));
            }

            if (plan.KitStart.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(Heading("KITS USED, EMPTIEST FIRST"));
                foreach (KeyValuePair<RepairKit, float> start in plan.KitStart.OrderBy(k => k.Value))
                {
                    float left = plan.PointsLeft(start.Key);
                    string usedUp = left <= PointsEpsilon ? " (used up)" : "";
                    sb.AppendLine(Muted($"{plan.KitNames[start.Key]}  {FormatPoints(start.Value)} → {FormatPoints(left)} pts{usedUp}"));
                }
            }

            if (plan.Warnings.Count > 0)
            {
                sb.AppendLine();
                foreach (string warning in plan.Warnings)
                {
                    sb.AppendLine($"<color={WarningColour}>{warning}</color>");
                }
            }

            sb.AppendLine();
            sb.Append($"Repair {itemsText}?");
            return sb.ToString();
        }

        private static string BuildWarningPopup(RepairPlan plan)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Your repair kits couldn't cover everything.");
            sb.AppendLine();
            foreach (string warning in plan.Warnings)
            {
                sb.AppendLine(warning);
            }
            sb.AppendLine();
            sb.Append("Click OK to continue.");
            return sb.ToString();
        }

        private static string Heading(string text) => $"<color={HeadingColour}>{text}</color>";

        private static string Muted(string text) => $"<color={MutedColour}>{text}</color>";

        private static string FormatPoints(float points) => points.ToString("#,0.#");

        private static string ItemName(Item item)
        {
            return item.ShortName.Localized();
        }
    }
}
