using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RepairAllEquipped
{
    /// <summary>The grip shown at the left of the controls while the move key is held. Dragging it moves them.</summary>
    public class MoveHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RepairAllControls Owner;

        public MoveHandle(IntPtr pointer) : base(pointer)
        {
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            Owner?.BeginMove(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Owner?.Move(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Owner?.EndMove();
        }
    }
}
