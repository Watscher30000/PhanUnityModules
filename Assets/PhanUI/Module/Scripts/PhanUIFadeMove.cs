using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
using System;

namespace Phan.PhanUI
{
    public class PhanUIFadeMove : MonoBehaviour
    {
        public enum FadeState
        {
            [InspectorName("FADE IN (OPEN)")]
            FADE_IN  = 0,
            [InspectorName("FADE OUT (CLOSE)")]
            FADE_OUT = 1
        }

        public enum MoveDirection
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

        protected FadeState state;

        protected Vector2 positionAnchor;
        protected Vector2 positionStart;
        protected Vector2 positionEnd;

        [Header("Elements")]
        [SerializeField] protected GameObject targetObject;
        [SerializeField] protected CanvasGroup targetCanvasGroup;

        [Header("Animation")]
        [SerializeField] protected MoveDirection fadeInDirection = MoveDirection.NORTH;
        [SerializeField] protected MoveDirection fadeOutDirection = MoveDirection.SOUTH;
        [Space]
        [SerializeField] protected Vector2 fadeDistance = new(100f, 100f);
        [SerializeField] protected AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField, Range(0.0f, 1.0f)] protected float fadeTime = 0.5f;
        protected Coroutine fadeRoutine;
        protected bool fadeRunning;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onFadeChange;
        [SerializeField] public UnityEvent onFadeIn;
        [SerializeField] public UnityEvent onFadeOut;

        public void OnValidate()
        {
            if (this.targetObject != null) this.targetCanvasGroup = this.targetObject.GetComponent<CanvasGroup>();

            this.fadeDistance.x = Mathf.Max(default, this.fadeDistance.x);
            this.fadeDistance.y = Mathf.Max(default, this.fadeDistance.y);
        }

        public FadeState GetState() => this.state;

        public bool IsFadeIn() => (this.state == FadeState.FADE_IN);
        public bool IsFadeOut() => (this.state == FadeState.FADE_OUT);

        protected Vector2 GetOffset(MoveDirection direction)
        {
            switch (direction)
            {
                case MoveDirection.NORTH:
                    return new(default, this.fadeDistance.y);

                case MoveDirection.EAST:
                    return new(this.fadeDistance.x, default);

                case MoveDirection.SOUTH:
                    return new(default, -this.fadeDistance.y);

                case MoveDirection.WEST:
                    return new(-this.fadeDistance.x, default);

                case MoveDirection.NONE:
                default:
                    return Vector2.zero;
            }
        }

        public bool IsFadeRunning() => this.fadeRunning;

        public void FadeIn()
        {
            Vector2 offset;

            if (this.IsFadeIn()) return;
            if (this.IsFadeRunning()) return;

            this.state = FadeState.FADE_IN;

            offset = this.GetOffset(this.fadeInDirection);

            this.positionAnchor = this.targetObject.transform.position;
            this.positionStart = (this.positionAnchor + offset);
            this.positionEnd = this.positionAnchor;

            this.onFadeChange?.Invoke();
            this.onFadeIn?.Invoke();

            if (this.fadeRoutine != null) this.StopCoroutine(this.fadeRoutine);

            this.fadeRoutine = this.StartCoroutine(this.FadeAnimation(true));
        }

        public void FadeOut()
        {
            Vector2 offset;

            if (this.IsFadeOut()) return;
            if (this.IsFadeRunning()) return;

            this.state = FadeState.FADE_OUT;

            offset = this.GetOffset(this.fadeOutDirection);

            this.positionAnchor = this.targetObject.transform.position;
            this.positionStart = this.positionAnchor;
            this.positionEnd = (this.positionAnchor + offset);

            this.onFadeChange?.Invoke();
            this.onFadeOut?.Invoke();

            if (this.fadeRoutine != null) this.StopCoroutine(this.fadeRoutine);

            this.fadeRoutine = this.StartCoroutine(this.FadeAnimation(false));
        }

        protected IEnumerator FadeAnimation(bool fade)
        {
            float elapsedTime = 0.0f,
                  atTime;
            Func<float, float> fadeFunc;

            if (fade) this.targetObject.SetActive(true);

            this.gameObject.transform.position = this.positionStart;

            if (fade) fadeFunc = (t) => Mathf.Lerp(0f, 1f, t);
            else fadeFunc = (t) => Mathf.Lerp(1f, 0f, t);

            this.fadeRunning = true;

            while (elapsedTime < this.fadeTime)
            {
                elapsedTime += Time.deltaTime;
                atTime = this.fadeCurve.Evaluate(elapsedTime / this.fadeTime);

                this.targetObject.transform.position = Vector2.Lerp(this.positionStart, this.positionEnd, atTime);
                this.targetCanvasGroup.alpha = fadeFunc(atTime);

                yield return null;
            }

            this.fadeRunning = false;

            this.targetObject.transform.position = this.positionEnd;

            this.targetCanvasGroup.alpha = (fade ? 1f : 0f);
            this.targetCanvasGroup.interactable = fade;
            this.targetCanvasGroup.blocksRaycasts = fade;

            if (!fade) this.targetObject.SetActive(false);

            this.targetObject.transform.position = this.positionAnchor;
        }
    }
}
