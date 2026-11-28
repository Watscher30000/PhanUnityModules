using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI
{
    public class PhanUIFadeMoveAnim : MonoBehaviour
    {
        public interface IReportElement
        {
            public void PhanOnStateChange(PhanUIFadeMoveAnim anim);

            public void PhanOnAnimStart(PhanUIFadeMoveAnim anim);
            public void PhanOnAnimEnd(PhanUIFadeMoveAnim anim);
        }

        public enum State
        {
            [InspectorName("FADE IN (OPEN)")]
            FADE_IN  = 0,
            [InspectorName("FADE OUT (CLOSE)")]
            FADE_OUT = 1
        }

        public enum Direction
        {
            NONE  = 0,
            [InspectorName("NORTH (UP)")]
            NORTH = 1,
            [InspectorName("EAST (RIGHT)")]
            EAST  = 2,
            [InspectorName("SOUTH (DOWN)")]
            SOUTH = 3,
            [InspectorName("WEST (LEFT)")]
            WEST  = 4,
        }

        protected State state = State.FADE_IN;

        protected Vector2 positionAnchor;
        protected Vector2 positionStart;
        protected Vector2 positionEnd;

        [Header("Elements")]
        [SerializeField] protected GameObject targetObject;
        [SerializeField] protected CanvasGroup targetCanvasGroup;
        [Space]
        [SerializeField] protected IReportElement reportObject;

        [Header("Animation")]
        [SerializeField] protected Direction fadeInDirection = Direction.NORTH;
        [SerializeField] protected Direction fadeOutDirection = Direction.SOUTH;
        [Space]
        [SerializeField] protected Vector2 fadeDistance = new(100f, 100f);
        [SerializeField] protected AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField, Range(0.0f, 1.0f)] protected float fadeTime = 0.5f;

        protected Coroutine animRoutine;
        protected bool animRunning;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onStateChange;
        [SerializeField] public UnityEvent onAnimStart;
        [SerializeField] public UnityEvent onAnimEnd;

        public void OnValidate()
        {
            if (this.targetObject != null) this.targetCanvasGroup = this.targetObject.GetComponent<CanvasGroup>();

            this.fadeDistance.x = Mathf.Max(default, this.fadeDistance.x);
            this.fadeDistance.y = Mathf.Max(default, this.fadeDistance.y);
        }

        public State GetState() => this.state;

        public bool IsFadeIn() => (this.state == State.FADE_IN);
        public bool IsFadeOut() => (this.state == State.FADE_OUT);

        protected Vector2 GetOffset(Direction direction)
        {
            switch (direction)
            {
                case Direction.NORTH:
                    return new(default, this.fadeDistance.y);

                case Direction.EAST:
                    return new(this.fadeDistance.x, default);

                case Direction.SOUTH:
                    return new(default, -this.fadeDistance.y);

                case Direction.WEST:
                    return new(-this.fadeDistance.x, default);

                case Direction.NONE:
                default:
                    return Vector2.zero;
            }
        }

        public bool IsAnimRunning() => this.animRunning;

        public void FadeIn()
        {
            Vector2 offset;

            if (this.IsFadeIn()) return;
            if (this.IsAnimRunning()) return;

            this.state = State.FADE_IN;

            offset = this.GetOffset(this.fadeInDirection);

            this.positionAnchor = this.targetObject.transform.position;
            this.positionStart = (this.positionAnchor + offset);
            this.positionEnd = this.positionAnchor;

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();

            if (this.animRoutine != null) this.StopCoroutine(this.animRoutine);

            this.animRoutine = this.StartCoroutine(this.FadeAnimation(true));
        }

        public void FadeOut()
        {
            Vector2 offset;

            if (this.IsFadeOut()) return;
            if (this.IsAnimRunning()) return;

            this.state = State.FADE_OUT;

            offset = this.GetOffset(this.fadeOutDirection);

            this.positionAnchor = this.targetObject.transform.position;
            this.positionStart = this.positionAnchor;
            this.positionEnd = (this.positionAnchor + offset);

            this.reportObject?.PhanOnStateChange(this);
            this.onStateChange?.Invoke();

            if (this.animRoutine != null) this.StopCoroutine(this.animRoutine);

            this.animRoutine = this.StartCoroutine(this.FadeAnimation(false));
        }

        protected IEnumerator FadeAnimation(bool fade)
        {
            float elapsedTime = default,
                  atTime;
            Func<float, float> fadeFunc;

            if (fade) this.targetObject.SetActive(true);

            this.gameObject.transform.position = this.positionStart;

            if (fade) fadeFunc = (t) => Mathf.Lerp(0f, 1f, t);
            else fadeFunc = (t) => Mathf.Lerp(1f, 0f, t);

            this.animRunning = true;

            this.reportObject?.PhanOnAnimStart(this);
            this.onAnimStart?.Invoke();

            while (elapsedTime < this.fadeTime)
            {
                elapsedTime += Time.deltaTime;
                atTime = this.fadeCurve.Evaluate(elapsedTime / this.fadeTime);

                this.targetObject.transform.position = Vector2.Lerp(this.positionStart, this.positionEnd, atTime);
                this.targetCanvasGroup.alpha = fadeFunc(atTime);

                yield return null;
            }

            this.animRunning = false;

            this.targetObject.transform.position = this.positionEnd;

            this.targetCanvasGroup.alpha = (fade ? 1f : 0f);
            this.targetCanvasGroup.interactable = fade;
            this.targetCanvasGroup.blocksRaycasts = fade;

            if (!fade) this.targetObject.SetActive(false);

            this.targetObject.transform.position = this.positionAnchor;

            this.reportObject?.PhanOnAnimEnd(this);
            this.onAnimEnd?.Invoke();
        }
    }
}
