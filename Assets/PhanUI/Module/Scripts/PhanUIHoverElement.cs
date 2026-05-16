using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIHoverElement : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public interface IHoverReportElement
        {
            public void PhanOnHoverChange(PhanUIHoverElement element);
            public void PhanOnHoverStart(PhanUIHoverElement element);
            public void PhanOnHoverEnd(PhanUIHoverElement element);
        }

        protected bool hoverState;

        [Header("Elements")]
        [SerializeField] protected IHoverReportElement reportObject;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onHoverChange;
        [SerializeField] public UnityEvent onHoverStart;
        [SerializeField] public UnityEvent onHoverEnd;

        public bool IsHover => this.hoverState;

        public void OnPointerEnter(PointerEventData eventData)
        {
            this.hoverState = true;

            this.reportObject?.PhanOnHoverChange(this);
            this.reportObject?.PhanOnHoverStart(this);

            this.onHoverChange?.Invoke();
            this.onHoverStart?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            this.hoverState = false;

            this.reportObject?.PhanOnHoverChange(this);
            this.reportObject?.PhanOnHoverEnd(this);

            this.onHoverChange?.Invoke();
            this.onHoverEnd?.Invoke();
        }
    }
}
