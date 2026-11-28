using System;
using System.Collections;
using System.Security.Cryptography;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Phan.PhanUI
{
    public class PhanUIScaleAnim : MonoBehaviour
    {
        public interface IReportElement
        {
            public void PhanOnStateChange(PhanUIScaleAnim anim);

            public void PhanOnAnimStart(PhanUIScaleAnim anim);
            public void PhanOnAnimEnd(PhanUIScaleAnim anim);
        }

        public enum State
        {
            DEFAULT = 0,
            SCALE = 1
        }

        public enum Act
        {
            [InspectorName("IGNORE (Base)")]
            IGNORE = 0,
            [InspectorName("ADD (Base + Value)")]
            ADD = 1,
            [InspectorName("MULTIPLY (Base * Value)")]
            MULTIPLY = 2
        }

        public State state = State.DEFAULT;

        public Vector3 vectorStart;
        public Vector3 vectorEnd;

        [Header("Elements")]
        [SerializeField] protected GameObject targetObject;
        [Space]
        [SerializeField] protected IReportElement reportObject;

        [Header("Animation")]
        [SerializeField] protected Vector3 scaleValue;
        [Space]
        [SerializeField] protected Act scaleAxisX;
        [SerializeField] protected Act scaleAxisY;
        [SerializeField] protected Act scaleAxisZ;
        [Space]
        [SerializeField] protected AnimationCurve scaleCurve = new AnimationCurve
        (
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.25f, 1.00f),
            new Keyframe(1.00f, 1.00f)
        );
        [Space]
        [SerializeField, Range(0.0f, 1.0f)] protected float animTime = 0.5f;

        protected Coroutine animRoutine;
        protected bool animRunning;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onStateChange;
        [SerializeField] public UnityEvent onAnimStart;
        [SerializeField] public UnityEvent onAnimEnd;

        public State GetState() => this.state;

        public bool IsDefaultState() => (this.state == State.DEFAULT);
        public bool IsScaleState() => (this.state == State.SCALE);

        protected Vector3 CalculateScaleVector(Vector3 origin, bool reverse)
        {
            return new
            (
                this.CalculateScaleValue(this.scaleAxisX, origin.x, this.scaleValue.x, reverse),
                this.CalculateScaleValue(this.scaleAxisY, origin.y, this.scaleValue.y, reverse),
                this.CalculateScaleValue(this.scaleAxisZ, origin.z, this.scaleValue.z, reverse)
            );
        }
        protected float CalculateScaleValue(Act act, float origin, float value, bool reverse)
        {
            switch (act)
            {
                default:
                case Act.IGNORE:
                    return origin;

                case Act.ADD:
                    if (reverse) return (origin - value);
                    else return (origin + value);

                case Act.MULTIPLY:
                    if (reverse) return (origin / value);
                    else return (origin * value);
            }
        }

        public bool IsAnimRunning() => this.animRunning;

        public void Scale()
        {
            if (this.IsScaleState()) return;
            if (this.IsAnimRunning()) return;

            this.state = State.SCALE;

            this.vectorStart = this.targetObject.transform.localScale;
            this.vectorEnd = this.CalculateScaleVector(this.vectorStart, false);

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();

            if (this.animRoutine != null) this.StopCoroutine(this.animRoutine);

            this.animRoutine = this.StartCoroutine(this.ScaleAnimation());
        }

        public void DeScale()
        {
            if (this.IsDefaultState()) return;
            if (this.IsAnimRunning()) return;

            this.state = State.DEFAULT;

            this.vectorStart = this.targetObject.transform.localScale;
            this.vectorEnd = this.CalculateScaleVector(this.vectorStart, true);

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();

            if (this.animRoutine != null) this.StopCoroutine(this.animRoutine);

            this.animRoutine = this.StartCoroutine(this.ScaleAnimation());
        }

        protected IEnumerator ScaleAnimation()
        {
            float elapsedTime = default,
                  atTime;

            this.targetObject.transform.localScale = this.vectorStart;

            this.animRunning = true;

            this.reportObject?.PhanOnAnimStart(this);
            this.onAnimStart?.Invoke();

            while (elapsedTime < this.animTime)
            {
                elapsedTime += Time.deltaTime;
                atTime = this.scaleCurve.Evaluate(elapsedTime / this.animTime);

                this.targetObject.transform.localScale = Vector3.Lerp(this.vectorStart, this.vectorEnd, atTime);

                yield return null;
            }

            this.animRunning = false;

            this.targetObject.transform.localScale = this.vectorEnd;

            this.reportObject?.PhanOnAnimEnd(this);
            this.onAnimEnd?.Invoke();
        }
    }
}
