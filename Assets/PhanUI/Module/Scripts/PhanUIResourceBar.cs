using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIResourceBar : MonoBehaviour
    {
        public enum TextDisplayType
        {
            NONE       = 0,
            [InspectorName("PERCENTAGE (25%)")]
            PERCENTAGE = 1,
            [InspectorName("SHORT (25)")]
            SHORT      = 2,
            [InspectorName("LONG (25|100)")]
            LONG       = 3
        }

        [Header("Value")]
        [SerializeField] protected float value = 50;
        [SerializeField] protected float valueMin = 0;
        [SerializeField] protected float valueMax = 100;
        protected float valueFill = 0.5f;
        protected float valueOld;
        protected float valueDiff;

        [Header("Elements")]
        [SerializeField] public Image bar;
        [SerializeField] public bool barDisplayGradient;
        [SerializeField] public Gradient barGradient;
        [Space]
        [SerializeField] public TMP_Text text;
        [SerializeField] public TextDisplayType textDisplayType;
        
        [Header("Animation")]
        [SerializeField, Range(0.0f, 0.5f)] protected float animationTime = 0.25f;
        protected Coroutine animationRoutine;

        [Header("Events")]
        [SerializeField] public UnityEvent onValueChange;
        [SerializeField] public UnityEvent onValueMin;
        [SerializeField] public UnityEvent onValueMax;

        public void ValidateValue()
        {
            float temp;

            if (this.valueMin > this.valueMax)
            {
                temp = this.valueMin;
                this.valueMin = this.valueMax;
                this.valueMax = temp;
            }

            this.value = Mathf.Clamp(this.value, this.valueMin, this.valueMax);
            this.valueFill = (this.value / this.valueMax);
            this.valueDiff = (this.value - this.valueOld);
        }

        public void SetValue(float value)
        {
            this.valueOld = this.value;
            this.value = value;

            this.ValidateValue();
        }
        public void SetValue(float value, float min, float max)
        {
            this.valueMin = min;
            this.valueMax = max;

            this.SetValue(value);
        }

        public void ModifyValue(float mod)
        {
            this.value += mod;

            this.ValidateValue();
        }

        public float GetValue() => this.value;
        public float GetValue(out float min, out float max, out float old, out float diff)
        {
            min = this.valueMin;
            max = this.valueMax;
            old = this.valueOld;
            diff = this.valueDiff;

            return this.value;
        }

        public void RenderState()
        {
            this.RenderTextValue();
            this.TriggerBarAnimation();
        }

        protected void RenderTextValue()
        {
            string textValue;

            if (this.text == null) return;

            switch (this.textDisplayType)
            {
                case TextDisplayType.LONG:
                    textValue = ($"{this.value} | {this.valueMax}");
                    break;

                case TextDisplayType.SHORT:
                    textValue = ($"{this.value}");
                    break;

                case TextDisplayType.PERCENTAGE:
                    textValue = ($"{Mathf.RoundToInt(this.valueFill * 100)} %");
                    break;

                case TextDisplayType.NONE:
                default:
                    textValue = string.Empty;
                    break;
            }

            this.text.SetText(textValue);
        }

        protected void UseGradient()
        {
            if (!this.barDisplayGradient) return;

            this.bar.color = this.barGradient.Evaluate(this.bar.fillAmount);
        }

        protected void TriggerBarAnimation()
        {
            if (Mathf.Approximately(this.bar.fillAmount, this.valueFill)) return;

            if (this.animationRoutine != null) this.StopCoroutine(this.animationRoutine);

            this.animationRoutine = this.StartCoroutine(this.BarAnimation(this.valueFill));
        }

        protected IEnumerator BarAnimation(float fillTarget)
        {
            float fillOrigin = this.bar.fillAmount;
            float elapsedTime = 0.0f;
            float time;

            while (elapsedTime < this.animationTime)
            {
                elapsedTime += Time.deltaTime;
                time = (elapsedTime / this.animationTime);

                this.bar.fillAmount = Mathf.Lerp(fillOrigin, fillTarget, time);

                this.UseGradient();

                yield return null;
            }

            this.bar.fillAmount = fillTarget;

            this.ThrowBarValueChange();
        }

        protected void ThrowBarValueChange()
        {
            if (this.value <= this.valueMin) this.onValueMin?.Invoke();
            if (this.value >= this.valueMax) this.onValueMax?.Invoke();

            this.onValueChange?.Invoke();
        }
    }
}
