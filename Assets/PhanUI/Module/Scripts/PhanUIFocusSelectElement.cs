using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIFocusSelectElement : MonoBehaviour
    {
        public interface IFocusReportElement
        {
            public void PhanOnStateChange(PhanUIFocusSelectElement element);
            public void PhanOnFocusStart(PhanUIFocusSelectElement element);
            public void PhanOnFocusEnd(PhanUIFocusSelectElement element);
            public void PhanOnSelectStart(PhanUIFocusSelectElement element);
            public void PhanOnSelectEnd(PhanUIFocusSelectElement element);
            public void PhanOnActivate(PhanUIFocusSelectElement element);
            public void PhanOnDeactivate(PhanUIFocusSelectElement element);
        }

        protected PhanUIFocusSelectState state = PhanUIFocusSelectState.NONE;
        protected bool activeState = true;

        [Header("Elements")]
        [SerializeField] protected IFocusReportElement reportObject;
        [Space]
        [SerializeField] protected PhanUIFocusSelectGroupElement groupObject;
        [Space]
        [SerializeField] protected PhanUIFocusSelectElement upObject;
        [SerializeField] protected PhanUIFocusSelectElement downObject;
        [SerializeField] protected PhanUIFocusSelectElement leftObject;
        [SerializeField] protected PhanUIFocusSelectElement rightObject;
        [Space]
        [SerializeField] protected PhanUIFocusSelectElement jumpObject;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onStateChange;
        [SerializeField] public UnityEvent onFocusStart;
        [SerializeField] public UnityEvent onFocusEnd;
        [SerializeField] public UnityEvent onSelectStart;
        [SerializeField] public UnityEvent onSelectEnd;
        [SerializeField] public UnityEvent onActivate;
        [SerializeField] public UnityEvent onDeactivate;

        public PhanUIFocusSelectState HasState => this.state;
        public bool HasActiveState => this.activeState;
        public PhanUIFocusSelectGroupElement Group => this.groupObject;
        public PhanUIFocusSelectElement Up => this.upObject;
        public PhanUIFocusSelectElement Down => this.downObject;
        public PhanUIFocusSelectElement Left => this.leftObject;
        public PhanUIFocusSelectElement Right => this.rightObject;
        public PhanUIFocusSelectElement Jump => this.jumpObject;

        protected void OnValidate()
        {
            if (!this.groupObject) this.groupObject = this.gameObject.GetComponentInParent<PhanUIFocusSelectGroupElement>();
        }

        public void SetGroupObject(PhanUIFocusSelectGroupElement group)
        {
            this.groupObject = group;
        }

        public void SetUpObject(PhanUIFocusSelectElement element)
        {
            this.upObject = element;
        }
        public void SetDownObject(PhanUIFocusSelectElement element)
        {
            this.downObject = element;
        }
        public void SetLeftObject(PhanUIFocusSelectElement element)
        {
            this.leftObject = element;
        }
        public void SetRightObject(PhanUIFocusSelectElement element)
        {
            this.rightObject = element;
        }
        public void SetJumpObject(PhanUIFocusSelectElement element)
        {
            this.jumpObject = element;
        }

        public void ToggleFocus() => this.SetFocus(!PhanUIFocusSelectSceneMaster.IsFocusState(this.state));
        public void SetFocus(bool value)
        {
            if (value) this.Focus();
            else this.DeFocus();
        }
        public void Focus()
        {
            switch (this.state)
            {
                default:
                case PhanUIFocusSelectState.FOCUS:
                case PhanUIFocusSelectState.BOTH:
                    break;

                case PhanUIFocusSelectState.NONE:
                    this.SubmitFocusStateChange(PhanUIFocusSelectState.FOCUS);
                    break;

                case PhanUIFocusSelectState.SELECT:
                    this.SubmitFocusStateChange(PhanUIFocusSelectState.BOTH);
                    break;
            }
        }
        public void DeFocus()
        {
            switch (this.state)
            {
                default:
                case PhanUIFocusSelectState.NONE:
                case PhanUIFocusSelectState.SELECT:
                    break;

                case PhanUIFocusSelectState.FOCUS:
                    this.SubmitFocusStateChange(PhanUIFocusSelectState.NONE);
                    break;

                case PhanUIFocusSelectState.BOTH:
                    this.SubmitFocusStateChange(PhanUIFocusSelectState.SELECT);
                    break;
            }
        }

        public void ToggleSelect() => this.SetSelect(!PhanUIFocusSelectSceneMaster.IsSelectState(this.state));
        public void SetSelect(bool value)
        {
            if (value) this.Select();
            else this.DeSelect();
        }
        public void Select()
        {
            switch (this.state)
            {
                default:
                case PhanUIFocusSelectState.SELECT:
                case PhanUIFocusSelectState.BOTH:
                    break;

                case PhanUIFocusSelectState.NONE:
                    this.SubmitSelectStateChange(PhanUIFocusSelectState.SELECT);
                    break;

                case PhanUIFocusSelectState.FOCUS:
                    this.SubmitSelectStateChange(PhanUIFocusSelectState.BOTH);
                    break;
            }
        }
        public void DeSelect()
        {
            switch (this.state)
            {
                default:
                case PhanUIFocusSelectState.NONE:
                case PhanUIFocusSelectState.FOCUS:
                    break;

                case PhanUIFocusSelectState.SELECT:
                    this.SubmitSelectStateChange(PhanUIFocusSelectState.NONE);
                    break;

                case PhanUIFocusSelectState.BOTH:
                    this.SubmitSelectStateChange(PhanUIFocusSelectState.FOCUS);
                    break;
            }
        }

        public void ToggleActive() => this.SetActive(!this.activeState);
        public void SetActive(bool value)
        {
            if (value) this.Activate();
            else this.DeActivate();
        }
        public void Activate() => this.SubmitActiveStateChange(true);
        public void DeActivate() => this.SubmitActiveStateChange(false);

        protected void SubmitFocusStateChange(PhanUIFocusSelectState state) => this.groupObject.HandleElementFocusStateSubmit(this, state, this.ConfirmFocusStateChange);
        protected void SubmitSelectStateChange(PhanUIFocusSelectState state) => this.groupObject.HandleElementSelectStateSubmit(this, state, this.ConfirmSelectStateChange);
        protected void SubmitActiveStateChange(bool state) => this.groupObject.HandleElementActiveStateSubmit(this, state, this.ConfirmActiveStateChange);

        protected void ConfirmFocusStateChange(PhanUIFocusSelectState state)
        {
            this.state = state;

            this.ReportFocusStateChange();
        }
        protected void ConfirmSelectStateChange(PhanUIFocusSelectState state)
        {
            this.state = state;

            this.ReportSelectStateChange();
        }
        protected void ConfirmActiveStateChange(bool state)
        {
            this.activeState = state;

            this.ReportActiveStateChange();
        }

        protected void ReportFocusStateChange()
        {
            if (this.state == PhanUIFocusSelectState.FOCUS || this.state == PhanUIFocusSelectState.BOTH)
            {
                this.reportObject?.PhanOnFocusStart(this);
                this.onFocusStart?.Invoke();
            }
            else
            {
                this.reportObject?.PhanOnFocusEnd(this);
                this.onFocusEnd?.Invoke();
            }

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();
        }
        protected void ReportSelectStateChange()
        {
            if (this.state == PhanUIFocusSelectState.SELECT || this.state == PhanUIFocusSelectState.BOTH)
            {
                this.reportObject?.PhanOnSelectStart(this);
                this.onSelectStart?.Invoke();
            }
            else
            {
                this.reportObject?.PhanOnSelectEnd(this);
                this.onSelectEnd?.Invoke();
            }

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();
        }
        protected void ReportActiveStateChange()
        {
            if (this.activeState)
            {
                this.reportObject?.PhanOnActivate(this);
                this.onActivate?.Invoke();
            }
            else
            {
                this.reportObject?.PhanOnDeactivate(this);
                this.onDeactivate?.Invoke();
            }

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();
        }
    }
}
