using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
using System;

namespace Phan.PhanUI
{
    public enum PhanUIFocusSelectState
    {
        NONE   = 0,

        FOCUS  = 1,
        SELECT = 2,

        BOTH   = 3
    }
}
