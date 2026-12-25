using System.Collections.Generic;

namespace Maengnori.Core
{
    public enum GameEventKind
    {
        Tap, Heavy,
        StoneHit, StoneBroken, StoneRises, ActCleared, ActStarted,
        ToneUnlocked, PatternUnlocked, KoanUnlocked, ArtUnlocked, InstrumentUnlocked,
        LotusBought, ArtBought, InstrumentBought, StarBought,
        StreakRecord, ChainMilestone, SelfRinging,
        FeverReady, FeverStart, FeverEnd,
        VisitorSpawned, VisitorCaught, VisitorLeft,
        GhostRing, Still, Achievement, Enlightened,
        Lightning, DrumBeat, RainStart, WindGust, KoiCalled, SilenceWave,
        TargetSpawned, TargetProgress, TargetDone,
        LayoutChanged, BellReady, BellRung, Ending, Offline,
        ScoreUnlocked, ScoreNote,
        BoatCame, BoatSang, BoatHeard, BoatMissed, BoatLeft, PhraseFound,
        // 찾아온 이. Index는 GuestId이고, Acts는 그 사람이 한 일, Hand는 손이 해낸 일이다
        GuestCame, GuestActs, GuestHand, GuestMiss, GuestHelped, GuestLeft
    }

    public struct GameEvent
    {
        public GameEventKind Kind;
        public float X, Y;
        public double Value;
        public int Index;
    }

    public sealed class EventQueue
    {
        readonly Queue<GameEvent> _q = new Queue<GameEvent>();

        public void Push(GameEventKind kind, float x = 0, float y = 0, double value = 0, int index = 0)
        {
            if (_q.Count > 512) _q.Dequeue();
            _q.Enqueue(new GameEvent { Kind = kind, X = x, Y = y, Value = value, Index = index });
        }

        public bool TryPop(out GameEvent e)
        {
            if (_q.Count == 0)
            {
                e = default;
                return false;
            }
            e = _q.Dequeue();
            return true;
        }

        public void Clear() => _q.Clear();
    }
}
