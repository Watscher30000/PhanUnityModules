using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIFocusSelectGroupElement : MonoBehaviour
    {
        public delegate void ConfirmFocusSelectStateChangeFunc(PhanUIFocusSelectState state);
        public delegate void ConfirmActiveStateChangeFunc(bool state);

        public interface IFocusGroupReportElement
        {
            public void PhanOnFocusChange(PhanUIFocusSelectGroupElement element);
            public void PhanOnFocusStart(PhanUIFocusSelectGroupElement element);
            public void PhanOnFocusEnd(PhanUIFocusSelectGroupElement element);
        }

        protected bool focusState = false;
        protected bool activeState = true;

        [Header("Elements")]
        [SerializeField] protected IFocusGroupReportElement reportObject;
        [Space]
        [SerializeField] protected PhanUIFocusSelectSceneMaster sceneMaster;
        [Space]
        [SerializeField] protected PhanUIFocusSelectElement focusObject;
        [SerializeField] protected PhanUIFocusSelectElement focusDefaultObject;
        [Space]
        [SerializeField] protected List<PhanUIFocusSelectElement> selectObjectList;
        [SerializeField] protected bool selectAllowMultiple = true;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onStateChange;
        [SerializeField] public UnityEvent onFocusStart;
        [SerializeField] public UnityEvent onFocusEnd;
        [SerializeField] public UnityEvent onSelectStart;
        [SerializeField] public UnityEvent onSelectEnd;
        [SerializeField] public UnityEvent onActivate;
        [SerializeField] public UnityEvent onDeactivate;

        public bool IsFocusGroup => this.focusState;
        public PhanUIFocusSelectElement FocusElement => this.focusObject;

        protected void OnValidate()
        {
            if (!this.sceneMaster) this.sceneMaster = FindAnyObjectByType<PhanUIFocusSelectSceneMaster>();
        }

        public void ShiftFocusUp() => this.ShiftFocus(this.focusObject.Up);
        public void ShiftFocusDown() => this.ShiftFocus(this.focusObject.Down);
        public void ShiftFocusLeft() => this.ShiftFocus(this.focusObject.Left);
        public void ShiftFocusRight() => this.ShiftFocus(this.focusObject.Right);
        public void ShiftFocusJump() => this.ShiftFocus(this.focusObject.Jump);
        protected void ShiftFocus(PhanUIFocusSelectElement element)
        {

        }

        public void HandleElementFocusStateSubmit(PhanUIFocusSelectElement element, PhanUIFocusSelectState state, ConfirmFocusSelectStateChangeFunc confirm_func)
        {
            bool value = PhanUIFocusSelectSceneMaster.IsFocusState(state);

            if (value)
            {

            }
            else
            {

            }
        }
        public void HandleElementSelectStateSubmit(PhanUIFocusSelectElement element, PhanUIFocusSelectState state, ConfirmFocusSelectStateChangeFunc confirm_func)
        {
            bool value = PhanUIFocusSelectSceneMaster.IsSelectState(state);

            if (value)
            {

            }
            else
            {

            }
        }
        public void HandleElementActiveStateSubmit(PhanUIFocusSelectElement element, bool state, ConfirmActiveStateChangeFunc confirm_func)
        {
            if (!state) element.DeSelect();

            confirm_func(state);
        }

    }
}
