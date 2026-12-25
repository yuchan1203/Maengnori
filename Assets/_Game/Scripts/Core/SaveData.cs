using System;
using System.Collections.Generic;

namespace Maengnori.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public long savedAtUnix;
        public RunState run = new RunState();
        public PermState perm = new PermState();
        public StatState stats = new StatState();
        public SettingState settings = new SettingState();
    }

    /// <summary>이번 밤. 고요에 들면 비워진다.</summary>
    [Serializable]
    public sealed class RunState
    {
        public double echo;
        /// <summary>맥놀이와 순풍을 뺀 초당 울림. 자리를 비운 몫은 이것으로 셈한다.</summary>
        public double calm;
        public double echoTotal;
        public double rate;
        public double seconds;
        public int[] lotus = new int[LakeParams.Tones];
        public int[] arts = new int[8];
        public int[] instruments = new int[4];
        public double growth;
        public double pulse;
        public float feverLeft;
        public double feverMult = 1;
        public float breath = 1;
        public int koan;
        public ulong seed = 1;
        public List<GhostState> specials = new List<GhostState>();
        public List<SeasonTargetState> targets = new List<SeasonTargetState>();
        public int targetsSpawned;
        public float nextTargetIn = 12;
    }

    [Serializable]
    public sealed class PermState
    {
        public int act;
        public int stones;
        public double stoneHp = -1;
        public bool finished;
        /// <summary>끝을 본 뒤에 다시 흐르는 하루의 때(0~1)와 지난 날의 수.</summary>
        public float hour;
        public int days;
        public int bell;
        public double afterglow;
        public double afterglowTotal;
        public double bestGain;
        public int nights;
        public int[] stars = new int[35];
        public List<GhostState> ghosts = new List<GhostState>();
        public bool[] enlightened = new bool[7];
        public bool[] achievements = new bool[64];
        public int pattern;
        public List<Stroke> strokes = new List<Stroke>();
        public int lotusAtPattern;
        public List<PatternSlot> saved = new List<PatternSlot>();
        public int guide;
        public bool introSeen;
        public bool autoLotus = true;
        public bool autoArts = true;
        /// <summary>정간보에 적은 가락. 0은 빈 칸이고 나머지는 Score.Note와 Score.Play로 만든 값이다.</summary>
        public int[] score = new int[Score.Cells];
        public bool scoreOn = true;
        /// <summary>참이면 내가 적은 가락 대신 되찾은 옛 노래를 울린다.</summary>
        public bool scoreOld;
        /// <summary>조각배의 사람과 되찾은 마디. 비트 번호는 Score.Phrases의 차례다.</summary>
        public int phrases;
        /// <summary>찾아온 이들을 도운 횟수. 차례는 GuestId와 같다.</summary>
        public int[] guests = new int[4];
    }

    [Serializable]
    public sealed class PatternSlot
    {
        public List<Stroke> strokes = new List<Stroke>();
    }

    /// <summary>지난밤이 남긴 여운꽃. 자리는 호수 반지름을 1로 본 값이다.</summary>
    [Serializable]
    public sealed class GhostState
    {
        public float x, y;
        public int act;
        public float strength = 1;
        public double total;
        public int chain;
    }

    /// <summary>얼음꽃과 새싹.</summary>
    [Serializable]
    public sealed class SeasonTargetState
    {
        public float x, y;
        public float need;
        public float got;
        public int kind; // 0 얼음꽃, 1 새싹
        [NonSerialized] public float room; // 저절로 찰 수 있는 남은 몫. 저장하지 않는다
    }

    [Serializable]
    public sealed class StatState
    {
        public double playSeconds;
        public double echoTotal;
        public double bestRate;
        public double resonances;
        public double overlaps;
        public double taps;
        public double heavies;
        public int bestChain;
        public int bestStreak;
        public float bestSaturation;
        public int visitors;
        public int fevers;
        public double bestFever;
        public int strokesDrawn;
        public int lotusBought;
        public double longestHandsOff;
        public double secondsAtAct0, secondsAtAct1, secondsAtAct2, secondsAtAct3, secondsAtAct4, secondsAtAct5;
    }

    [Serializable]
    public sealed class SettingState
    {
        public float master = 0.85f, music = 0.7f, sfx = 0.8f, ambient = 0.7f;
        public bool scientific;
        public bool reduceMotion;
        public int effects = 2;      // 0 적게, 1 보통, 2 많게
        public bool fullscreen = true;
        public bool vsync = true;
        public int uiScale = 1;      // 0 작게, 1 보통, 2 크게, 3 아주 크게
        public int fitted;           // 「빛」을 어느 무게까지 맞춰 보았는지. 손으로 고르면 끝까지 맞춘 것으로 친다
    }
}
