using UnityEngine;

namespace Maengnori
{
    /// <summary>미리 구워 둔 소리. Tools/AudioForge/forge.py가 만들고 SceneBuilder가 이름으로 채운다.</summary>
    public sealed class AudioBank : ScriptableObject
    {
        [Header("다섯 음과 여운꽃. 음마다 낮은 것부터")]
        public AudioClip[] gung;
        public AudioClip[] sang, u, gak, chi, ghost;
        [Header("두드림과 사건")]
        public AudioClip tap;
        public AudioClip heavy, charge, stoneHit, stoneBreak, stoneRise, feverStart, bigBell, windBell, cloudGong, woodenFish, drum;
        public AudioClip thunder, silence, still, starLit, visitorCatch, targetDone;
        [Header("화면")]
        public AudioClip uiHover;
        public AudioClip uiClick, uiBuy, uiDeny, uiOpen, uiClose, brush, achievement, unlock;
        [Header("바탕. 계절 차례")]
        public AudioClip[] ambience;
        public AudioClip[] pads;
        public AudioClip title, feverLoop, rainLoop, dawn;

        public AudioClip[] Tone(int t)
        {
            switch (t)
            {
                case 0: return gung;
                case 1: return sang;
                case 2: return u;
                case 3: return gak;
                case 4: return chi;
                default: return ghost;
            }
        }
    }
}
