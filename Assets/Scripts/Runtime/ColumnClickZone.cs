using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ConnectFour.Runtime
{
    /// <summary>
    /// Full-column pointer interaction zone for hovering and dropping discs.
    /// </summary>
    public sealed class ColumnClickZone : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public int ColumnIndex { get; private set; }

        public event Action<int> Hovered;
        public event Action<int> Unhovered;
        public event Action<int> Clicked;

        public void Initialize(int columnIndex)
        {
            ColumnIndex = columnIndex;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered?.Invoke(ColumnIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Unhovered?.Invoke(ColumnIndex);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Clicked?.Invoke(ColumnIndex);
            }
        }
    }
}
