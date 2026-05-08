using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Phan.PhanData
{
    public abstract class PhanContextData<T, U>
        where T : PhanColorContextData, new()
        where U : PhanUISoundContextData, new()
    {
        public PhanContextData()
        {
            this.ColorContextList = new T[] { new() };
            this.ColorContextIndex = default;

            this.SoundContext = new();
        }

        public T[] ColorContextList { get; set; }
        public int ColorContextIndex { get; set; }
        [JsonIgnore]
        public T ColorTemplate => this.ColorContextList[this.ColorContextIndex];

        public PhanUISoundContextData SoundContext { get; set; }
    }

    public class PhanColorContextData
    {
        public const string DEFAULT_COLOR_WHITE_HEXCODE = "000000FF";
        public const string DEFAULT_COLOR_BLACK_HEXCODE = "FFFFFFFF";

        public PhanColorContextData()
        {

        }



    }

    public class PhanUISoundContextData
    {
        public const float SOUND_MAX = 100f;
        public const float SOUND_MIN = 000f;

        public PhanUISoundContextData()
        {
            this.All = PhanUISoundContextData.SOUND_MAX;
            this.AllMute = false;
            this.Music = PhanUISoundContextData.SOUND_MAX;
            this.MusicMute = false;
            this.Sound = PhanUISoundContextData.SOUND_MAX;
            this.SoundMute = false;
            this.Voice = PhanUISoundContextData.SOUND_MAX;
            this.VoiceMute = false;
        }

        public float All { get; set; }
        public bool AllMute { get; set; }
        public float Music { get; set; }
        public bool MusicMute { get; set; }
        public float Sound { get; set; }
        public bool SoundMute { get; set; }
        public float Voice { get; set; }
        public bool VoiceMute { get; set; }
    }
}
