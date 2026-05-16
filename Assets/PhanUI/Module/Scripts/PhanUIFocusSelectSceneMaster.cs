using Phan.PhanData;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Phan.PhanUI.PhanUIFocusSelectGroupElement;

namespace Phan.PhanUI
{
    public class PhanUIFocusSelectSceneMaster : MonoBehaviour
    {
        public interface IFocusSceneMasterReportElement
        {
            public void PhanOnFocusChange(PhanUIFocusSelectSceneMaster element);
            public void PhanOnFocusStart(PhanUIFocusSelectSceneMaster element);
            public void PhanOnFocusEnd(PhanUIFocusSelectSceneMaster element);
        }

        [Header("Elements")]
        [SerializeField] protected IFocusGroupReportElement reportObject;
        [Space]
        [SerializeField] protected PhanUIFocusSelectGroupElement focusGroup;
        [SerializeField] protected PhanUIFocusSelectElement focusObject;

        [Header("Events")]
        [Space]
        [SerializeField] public UnityEvent onFocusChange;
        [SerializeField] public UnityEvent onFocusStart;
        [SerializeField] public UnityEvent onFocusEnd;

        public static bool IsFocusState(PhanUIFocusSelectState state)
        {
            switch (state)
            {
                default:
                case PhanUIFocusSelectState.NONE:
                case PhanUIFocusSelectState.SELECT:
                    return false;

                case PhanUIFocusSelectState.FOCUS:
                case PhanUIFocusSelectState.BOTH:
                    return true;
            }
        }
        public static bool IsSelectState(PhanUIFocusSelectState state)
        {
            switch (state)
            {
                default:
                case PhanUIFocusSelectState.NONE:
                case PhanUIFocusSelectState.FOCUS:
                    return false;

                case PhanUIFocusSelectState.SELECT:
                case PhanUIFocusSelectState.BOTH:
                    return true;
            }
        }
    }
}
