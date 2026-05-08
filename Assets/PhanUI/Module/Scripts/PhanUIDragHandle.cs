using UnityEngine;
using UnityEngine.EventSystems;

namespace Phan.PhanUI
{
    public class PhanUIDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] public Canvas canvas;
        [SerializeField] public RectTransform dragTransform;

        public void OnPointerDown(PointerEventData eventData) => this.dragTransform.anchoredPosition = (eventData.delta / this.canvas.scaleFactor);

        public void OnDrag(PointerEventData eventData) => this.dragTransform?.SetAsLastSibling();
    }
}
