using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI
{
    public abstract class PhanUIActionBar : MonoBehaviour
    {

        public abstract void RenderState();


        protected abstract void ThrowActionBarValueChange();
    }
}
