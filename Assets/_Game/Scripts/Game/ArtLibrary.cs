using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori
{
    /// <summary>씬이 쓰는 재질과 소리, 화면 문서를 한곳에 모은다. 셰이더가 빌드에 빠지지 않게 하는 역할도 한다.</summary>
    public sealed class ArtLibrary : ScriptableObject
    {
        [Header("연꽃과 물")]
        public Material lotus;
        public Material pad, ring, decal, path, glow, water;
        [Header("하늘과 산")]
        public Material sky;
        public Material mountainNear, mountainMid, mountainFar, islet;
        [Header("사물")]
        public Material solid;
        public Material stone, creature, lantern;
        [Header("빛과 공기")]
        public Material ambience;
        public Material mote;
        [Header("화면")]
        public PanelSettings panel;
        public StyleSheet style;
        /// <summary>글과 선을 탁본 자국으로 바꾸는 필터의 재질, 그리고 먹을 두드린 바탕.</summary>
        public Material rub;
        public Texture2D rubbing;
        /// <summary>찍은 호수를 탁본으로 바꾸는 재질.</summary>
        public Material print;
        [Header("소리")]
        public AudioBank audio;
    }
}
