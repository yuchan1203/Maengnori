using UnityEngine;

namespace Maengnori
{
    /// <summary>
    /// 미리 구워 둔 소리. Tools/AudioForge의 forge.py가 셈으로 빚고 eleven.py가 받아 온 원본을 다듬는다.
    /// SceneBuilder가 이름으로 채운다.
    /// </summary>
    public sealed class AudioBank : ScriptableObject
    {
        [Header("다섯 음과 여운꽃. 음마다 낮은 것부터")]
        public AudioClip[] gung;
        public AudioClip[] sang, u, gak, chi, ghost;
        [Header("두드림과 사건. 여럿이면 번갈아 난다")]
        public AudioClip[] stoneDull;
        public AudioClip[] thunder;
        public AudioClip tap, stoneHit, heavy, charge, stoneBreak, stoneRise, feverStart, bigBell, windBell, cloudGong, woodenFish, koi, drum;
        public AudioClip silence, still, starLit, visitorCatch, targetDone, enlightened;
        [Header("찾아오는 것(두루미 나방 제비)과 돋는 것(얼음꽃 새싹)")]
        public AudioClip[] visitors;
        public AudioClip[] targets, frostTouch, sproutTouch;
        [Header("붓과 탁본. 종이를 대고, 먹을 두드리고, 걷는다")]
        public AudioClip[] brush;
        public AudioClip[] inkDab;
        public AudioClip brushUp, brushDown, loopClose, scrollOpen, scrollClose;
        [Header("바뀌는 계절(가을부터 제야까지)과 종각")]
        public AudioClip[] seasons;
        public AudioClip pavilionRise, bellReady;
        [Header("악보의 줄. 낮은 궁상우각치부터 세 옥타브")]
        public AudioClip[] song;
        [Header("조각배의 대금. 가운데 우와 치, 높은 궁상각치의 차례")]
        public AudioClip[] flute;
        public AudioClip boat, page, peel;
        [Header("찾아온 이들의 싸리비와 흙, 물살과 방울. 물보라는 개가 뛰어드는 것과 막대가 떨어지는 것이다")]
        public AudioClip[] broom;
        public AudioClip[] earth, lap, splash;
        public AudioClip collar;
        [Header("화면")]
        public AudioClip[] plant;
        public AudioClip uiHover, uiClick, uiBuy, uiDeny, uiOpen, uiClose, achievement, unlock;
        [Header("바탕. 계절 차례")]
        public AudioClip[] ambience;
        public AudioClip[] pads;
        public AudioClip title, feverLoop, rainLoop, dawn, morning;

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
