using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIClickElement : MonoBehaviour, IPointerClickHandler
    {
        public interface IClickReportElement
        {
            public void PhanOnClick(PhanUIClickElement element);
            public void PhanOnLeftClick(PhanUIClickElement element);
            public void PhanOnMiddleClick(PhanUIClickElement element);
            public void PhanOnRightClick(PhanUIClickElement element);
        }

        [Header("Elements")]
        [SerializeField] protected IClickReportElement reportObject;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onClick;
        [SerializeField] public UnityEvent onLeftClick;
        [SerializeField] public UnityEvent onMiddleClick;
        [SerializeField] public UnityEvent onRightClick;

        public void OnPointerClick(PointerEventData eventData)
        {
            switch (eventData.button)
            {
                default:
                case PointerEventData.InputButton.Left:
                    this.reportObject?.PhanOnLeftClick(this);
                    this.onLeftClick?.Invoke();
                    break;

                case PointerEventData.InputButton.Middle:
                    this.reportObject?.PhanOnMiddleClick(this);
                    this.onMiddleClick?.Invoke();
                    break;

                case PointerEventData.InputButton.Right:
                    this.reportObject?.PhanOnRightClick(this);
                    this.onRightClick?.Invoke();
                    break;
            }

            this.reportObject?.PhanOnClick(this);
            this.onClick?.Invoke();
        }
    }
}
