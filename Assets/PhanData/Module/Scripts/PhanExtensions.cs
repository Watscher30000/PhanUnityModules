using System;
using System.Collections.Generic;
using UnityEngine;

namespace Phan.PhanData
{
    public static class PhanExtensions
    {
        public static int PlusOne(this int num) => (num + 1);
        public static int MinusOne(this int num) => (num - 1);

        public static string ToRGBAHexcode(this Color color) => ColorUtility.ToHtmlStringRGBA(color);
        public static void FromRGBAHexcode(this ref Color color, string hexcode)
        {
            Color result;

            if (ColorUtility.TryParseHtmlString(hexcode, out result))
            {
                color.r = result.r;
                color.g = result.g;
                color.b = result.b;
                color.a = result.a;
            }
        }
    }
}
