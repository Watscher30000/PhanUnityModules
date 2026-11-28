using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Phan.PhanUI.Test
{
    public class UITestController : MonoBehaviour
    {
        public PhanUIResourceBar bar;

        public Button up;
        public TMP_Text up_text;
        public float up_value;

        public Button down;
        public TMP_Text down_text;
        public float down_value;

        public PhanUIFadeMoveAnim fadeMove;
        public PhanUIScaleAnim scale;

        public System.Random random;

        public void Awake()
        {
            this.random = new();

            this.bar.RenderState();

            this.CalculateValues();
        }

        protected void CalculateValues()
        {
            this.up_value = (5f * random.Next(1, 20));
            this.down_value = -(5f * random.Next(1, 20));

            this.up_text.text = ($"UP\n[{this.up_value}]");
            this.down_text.text = ($"DOWN\n[{this.down_value}]");
        }

        public void Up()
        {
            this.bar.ModifyValue(this.up_value);
            this.bar.RenderState();

            this.CalculateValues();
        }

        public void Down()
        {
            this.bar.ModifyValue(this.down_value);
            this.bar.RenderState();

            this.CalculateValues();

            this.CalculateValues();
        }

        public void ToggleWindow()
        {
            if (this.fadeMove.IsFadeIn()) this.fadeMove.FadeOut();
            else this.fadeMove.FadeIn();
        }

        public void SquashStrech()
        {
            if (this.scale.IsScaleState()) this.scale.DeScale();
            else this.scale.Scale();
        }
    }
}
