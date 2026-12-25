using System.Collections.Generic;
using UnityEngine;
using Maengnori.Core;
using Maengnori.UI;

namespace Maengnori
{
    /// <summary>
    /// 물결이 연꽃에 닿을 때마다 음이 난다. 손으로 두드린 소리는 곧바로, 저절로 도는 울림은 박자에 맞춰
    /// 골라서 낸다. 길 위의 자리마다 음높이가 정해져 있어 그은 길이 곧 가락이 된다.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const int NoteVoices = 40, FxVoices = 14;
        const double Beat = 0.2;
        // 길을 따라가는 동안 옥타브가 그리는 물결
        static readonly int[] Contour = { 1, 1, 2, 1, 0, 1, 2, 2, 1, 0, 1, 2 };

        struct Cue { public NoteEvent N; public float Weight; }

        GameHost _host;
        AudioBank _bank;
        readonly AudioSource[] _notes = new AudioSource[NoteVoices];
        readonly double[] _until = new double[NoteVoices];
        readonly AudioSource[] _fx = new AudioSource[FxVoices];
        readonly List<Cue> _cues = new List<Cue>();
        double _nextBeat;
        // 악보의 첫 박이 울린 때. 박마다 조금씩 고쳐 화면의 빠르기를 따라간다
        double _songFrom = double.NaN;
        float _hush = 1;
        // 헤엄치는 개의 다음 발짓까지 남은 때와 발짓의 수
        float _paddle;
        int _strokes;
        int _direct;
        // 마지막으로 난 때와, 묶음에서 마지막으로 고른 것. 열쇠는 소리 하나이거나 묶음이다
        readonly Dictionary<object, float> _last = new Dictionary<object, float>();
        readonly Dictionary<AudioClip[], int> _turn = new Dictionary<AudioClip[], int>();
        readonly float[] _starts = new float[FxVoices];

        sealed class Loop
        {
            public AudioSource A, B;
            public AudioClip Now;
            public float Mix = 1, Level;
        }

        readonly Loop _pad = new Loop(), _air = new Loop();
        AudioSource _fever, _rain, _charge, _dawn, _morning;
        AudioLowPassFilter _water;
        float _clear = 22000, _duck = 1, _noteLevel = 1, _musicFade = 1, _bed = 1, _readyAt;
        bool _risePending, _ended, _rising, _bellReady;

        Game G => _host.Game;
        SettingState S => G.Data.settings;

        public void Init(GameHost host)
        {
            _host = host;
            _bank = host.Art.audio;
            if (_bank == null) { enabled = false; return; }
            for (int i = 0; i < NoteVoices; i++) _notes[i] = Source("Note " + i, false);
            for (int i = 0; i < FxVoices; i++) _fx[i] = Source("Fx " + i, false);
            _pad.A = Source("Pad A", true);
            _pad.B = Source("Pad B", true);
            _air.A = Source("Air A", true);
            _air.B = Source("Air B", true);
            _fever = Source("Fever", true, _bank.feverLoop);
            _rain = Source("Rain", true, _bank.rainLoop);
            _charge = Source("Charge", false, _bank.charge);
            _dawn = Source("Dawn", false, _bank.dawn);
            _morning = Source("Morning", true, _bank.morning);
            // 웹에서는 유니티의 필터가 돌지 않아 브라우저의 것을 쓴다
            if (!Web.On)
            {
                _water = host.MainCamera.gameObject.AddComponent<AudioLowPassFilter>();
                _water.cutoffFrequency = _clear;
            }
            else
            {
                Web.Mend();
                Web.Muffle(_clear); // 먼저 끼워 두지 않으면 그 전에 튼 소리가 물을 비켜 간다
                // 브라우저는 다 풀기 전에는 소리를 내지 못한다. 짧은 것은 미리 풀어 처음부터 제때 나게 한다
                foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) if (!c.loadInBackground) c.LoadAudioData();
            }
            UiSound.Play = Named;
            UiSound.Note = Preview;
        }

        void OnDestroy()
        {
            if (UiSound.Play == Named) UiSound.Play = null;
            if (UiSound.Note == Preview) UiSound.Note = null;
        }

        AudioSource Source(string label, bool loop, AudioClip clip = null)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.clip = clip;
            s.spatialBlend = 0;
            s.priority = loop ? 10 : 128;
            s.volume = 0;
            return s;
        }

        // ─── 한 번 나는 소리 ──────────────────────────────────────────

        /// <summary>
        /// 어느 크기를 따르는가. 치고 울리는 것은 「울림」, 부르고 받는 가락은 「음악」, 비질과 물살처럼 절로 나는 것은 「바람」이다.
        /// 「울림」을 줄여 둔 사람에게도 누가 와서 무엇을 하는지는 들려야 한다.
        /// </summary>
        enum Dial { Echo, Tune, Air }

        float Level(Dial by) => (by == Dial.Tune ? S.music : by == Dial.Air ? S.ambient : S.sfx) * S.master;

        void Fx(AudioClip clip, float volume = 1, float pitch = 1, float gap = 0, float pan = 0, float delay = 0, Dial by = Dial.Echo)
        {
            if (clip == null || !Rested(clip, gap)) return;
            // 아직 울리는 소리를 끊지 않게 빈자리를 찾는다. 다 찼으면 가장 먼저 난 것이 자리를 내준다
            int at = 0;
            for (int k = 0; k < FxVoices; k++)
            {
                if (!_fx[k].isPlaying) { at = k; break; }
                if (_starts[k] < _starts[at]) at = k;
            }
            var s = _fx[at];
            _starts[at] = Time.unscaledTime + delay;
            s.clip = clip;
            s.pitch = pitch;
            s.panStereo = pan;
            s.volume = volume * Level(by);
            if (delay > 0) s.PlayDelayed(delay);
            else s.Play();
        }

        /// <summary>같은 일이 거듭돼도 똑같이 들리지 않게, 방금 난 것을 빼고 하나를 고른다.</summary>
        void Fx(AudioClip[] set, float volume = 1, float pitch = 1, float gap = 0, float pan = 0, float delay = 0, Dial by = Dial.Echo)
        {
            if (set == null || set.Length == 0 || !Rested(set, gap)) return;
            int k = Random.Range(0, set.Length);
            if (set.Length > 1 && _turn.TryGetValue(set, out int before) && k == before) k = (k + Random.Range(1, set.Length)) % set.Length;
            _turn[set] = k;
            Fx(set[k], volume, pitch, 0, pan, delay, by);
        }

        /// <summary>노와 비, 흙과 물살, 짐승처럼 치지 않아도 나는 소리.</summary>
        void Stir(AudioClip clip, float volume, float pitch = 1, float gap = 0, float pan = 0, float delay = 0) => Fx(clip, volume, pitch, gap, pan, delay, Dial.Air);
        void Stir(AudioClip[] set, float volume, float pitch = 1, float gap = 0, float pan = 0, float delay = 0) => Fx(set, volume, pitch, gap, pan, delay, Dial.Air);

        bool Rested(object key, float gap)
        {
            if (gap <= 0) return true;
            if (_last.TryGetValue(key, out float at) && Time.unscaledTime - at < gap) return false;
            _last[key] = Time.unscaledTime;
            return true;
        }

        static AudioClip At(AudioClip[] set, int i) => set != null && i >= 0 && i < set.Length ? set[i] : null;

        void Named(string name)
        {
            switch (name)
            {
                // 아직 막힌 동안 스친 것까지 쌓이면 처음 누를 때 한꺼번에 난다
                case "hover": if (Web.Hears) Fx(_bank.uiHover, 0.5f, 1, 0.03f); break;
                case "click": Fx(_bank.uiClick, 0.7f, 1, 0.03f); break;
                case "deny": Fx(_bank.uiDeny, 0.7f, 1, 0.12f); break;
                case "open": Fx(_bank.uiOpen, 0.9f, 1, 0.05f); break;
                case "close": Fx(_bank.uiClose, 0.8f, 1, 0.05f); break;
                case "buy": Fx(_bank.uiBuy, 0.7f, 1 + Random.Range(-0.03f, 0.05f), 0.055f); break;
                case "plant": Fx(_bank.plant, 0.7f, Random.Range(0.94f, 1.08f), 0.055f); break;
                case "brush": Fx(_bank.brush, 0.9f, Random.Range(0.94f, 1.06f), 0.1f); break;
                case "brushUp": Fx(_bank.brushUp, 0.8f); break;
                case "brushDown": Fx(_bank.brushDown, 0.8f); break;
                case "loop": Fx(_bank.loopClose, 0.8f); break;
                case "page": Fx(_bank.page, 0.7f, Random.Range(0.96f, 1.05f), 0.08f); break;
                case "peel": Fx(_bank.peel, 0.8f, Random.Range(0.97f, 1.03f), 0.2f); break;
                case "wipe": Fx(_bank.uiClick, 0.45f, 0.72f, 0.03f); break;
                case "scroll": Fx(_bank.scrollOpen, 0.8f); break;
                case "roll": Fx(_bank.scrollClose, 0.7f); break;
                // 큰 방망이와 작은 방망이
                case "dab": Fx(_bank.inkDab, 0.55f, Random.Range(0.90f, 1.05f), 0.02f); break;
                case "pat": Fx(_bank.inkDab, 0.34f, Random.Range(1.25f, 1.42f), 0.02f); break;
                case "enter": Fx(_bank.tap, 0.62f); break;
                // 손으로 흔든 풍경은 저절로 부는 바람보다 또렷하다. 뒤따르는 바람 소리는 간격에 걸려 겹치지 않는다
                case "chime": Fx(_bank.windBell, 0.55f, 1, 0.05f); break;
                case "still": Fx(_bank.still, 1); break;
                case "dawn":
                    _ended = true;
                    _dawn.volume = S.music * S.master;
                    _dawn.Play();
                    break;
            }
        }

        float Pan(float x) => Mathf.Clamp(x / Mathf.Max(1, G.LakeRadius), -1, 1) * 0.55f;

        public void OnEvent(in GameEvent e)
        {
            if (_bank == null) return;
            switch (e.Kind)
            {
                // 편지를 미는 동안에는 물방울보다 물살이 앞에 들리게 한다
                case GameEventKind.Tap: Fx(_bank.tap, G.Playing(GuestId.Writer) ? 0.34f : 0.62f, Random.Range(0.94f, 1.07f), 0.04f, Pan(e.X)); break;
                case GameEventKind.Heavy: Fx(_bank.heavy, 0.55f + 0.4f * (float)e.Value, 1.06f - 0.1f * (float)e.Value, 0, Pan(e.X)); break;
                case GameEventKind.StoneHit:
                    // 조건을 못 맞춘 물결은 돌에 둔하게 부딪히고 만다. 저절로 이는 물결마다 나므로 드문드문 낸다
                    if (e.Index <= 0) { Fx(_bank.stoneDull, 0.24f, Random.Range(0.92f, 1.08f), 1.1f, Pan(e.X)); break; }
                    Fx(_bank.stoneHit, 0.20f + 0.5f * Mathf.Clamp01((float)(e.Value * 40)), Random.Range(0.86f, 1.14f), 0.13f, Pan(e.X));
                    break;
                case GameEventKind.StoneBroken: Fx(_bank.stoneBreak, 1); _duck = 0.15f; break;
                case GameEventKind.StoneRises: _risePending = true; break;
                case GameEventKind.FeverReady:
                    // 조금 어긋난 두 소리를 겹쳐 진짜 맥놀이가 들리게 한다
                    if (Time.unscaledTime < _readyAt || _bank.ghost == null || _bank.ghost.Length == 0) break;
                    _readyAt = Time.unscaledTime + 10;
                    Fx(_bank.ghost[0], 0.42f, 1);
                    Fx(_bank.ghost[0], 0.42f, 1.011f);
                    break;
                case GameEventKind.FeverStart: Fx(_bank.feverStart, 0.95f); _duck = 0.5f; break;
                case GameEventKind.WindGust: Fx(_bank.windBell, 0.26f, Random.Range(0.96f, 1.05f), 1.6f, Pan(e.X)); break;
                case GameEventKind.RainStart: Fx(_bank.cloudGong, e.Index == 1 ? 0.75f : 0.35f, 1, 1); break;
                case GameEventKind.KoiCalled: Fx(_bank.woodenFish, 0.85f); Fx(_bank.koi, 0.5f, 1, 0, 0, 1.1f); break;
                case GameEventKind.DrumBeat: Fx(_bank.drum, Mathf.Clamp(0.45f + 0.15f * (float)e.Value, 0, 1)); break;
                case GameEventKind.Lightning: Fx(_bank.thunder, 0.42f, Random.Range(0.88f, 1.1f), 1, Pan(e.X)); break;
                case GameEventKind.SilenceWave: Fx(_bank.silence, 0.5f, 1, 2, Pan(e.X)); break;
                case GameEventKind.StarBought: Fx(_bank.starLit, 0.8f, Random.Range(0.98f, 1.03f), 0.06f); break;
                case GameEventKind.VisitorSpawned: Fx(At(_bank.visitors, e.Index), 0.6f, 1, 0, Pan(e.X)); break;
                case GameEventKind.VisitorCaught:
                    Fx(_bank.visitorCatch, 0.75f, 1, 0, Pan(e.X));
                    Fx(At(_bank.visitors, e.Index), 0.5f, 1.12f, 0, Pan(e.X), 0.12f);
                    break;
                case GameEventKind.TargetSpawned: Fx(At(_bank.targets, e.Index), 0.55f, 1, 0, Pan(e.X)); break;
                // 다 차 갈수록 높아진다
                case GameEventKind.TargetProgress:
                    Fx(e.Index == 0 ? _bank.frostTouch : _bank.sproutTouch, 0.42f, 0.9f + 0.45f * Mathf.Clamp01((float)e.Value), 0.07f, Pan(e.X));
                    break;
                case GameEventKind.TargetDone: Fx(_bank.targetDone, 0.9f, 1, 0, Pan(e.X)); break;
                case GameEventKind.Achievement: Fx(_bank.achievement, 0.5f, 1, 1.2f); break;
                case GameEventKind.ToneUnlocked:
                case GameEventKind.InstrumentUnlocked:
                case GameEventKind.PatternUnlocked:
                case GameEventKind.KoanUnlocked: Fx(_bank.unlock, 0.75f, 1, 3f, 0, 0.4f); break;
                case GameEventKind.Enlightened: Fx(_bank.enlightened, 0.8f, 1, 3f, 0, 0.4f); break;
                case GameEventKind.ActStarted: Fx(At(_bank.seasons, e.Index - 1), 0.8f); break;
                case GameEventKind.BellRung:
                    Fx(_bank.bigBell, 1);
                    _duck = 0.35f;
                    // 문간에서 자던 개가 고개를 든다
                    if (G.Helped(GuestId.Dog)) Stir(_bank.collar, 0.3f, 1, 0, 0, 0.7f);
                    break;
                case GameEventKind.ScoreNote: if (Core.Score.IsNote(e.Index)) Song(e); break;
                case GameEventKind.BoatCame: Stir(_bank.boat, 0.7f, 1, 0, Pan(e.X)); break;
                case GameEventKind.BoatLeft: Stir(_bank.boat, 0.45f, 0.94f, 0, Pan(e.X)); break;
                case GameEventKind.BoatSang: Fx(Flute(e.Index), 0.95f, 1, 0, Pan(e.X) * 0.6f, by: Dial.Tune); break;
                case GameEventKind.BoatHeard:
                    // 맞게 받으면 대금이 같은 음을 나직이 겹친다. 꽃 소리만으로는 호수의 종소리와 가려지지 않는다
                    Fx(At(_bank.song, e.Index - 1), 1, 1, 0, Pan(e.X), by: Dial.Tune);
                    Fx(Flute(e.Index), 0.45f, 1, 0, Pan(e.X) * 0.6f, by: Dial.Tune);
                    break;
                case GameEventKind.BoatMissed: Fx(_bank.stoneDull, 0.5f, 1.1f, 0, Pan(e.X)); break;
                case GameEventKind.PhraseFound: Again(); break;
                case GameEventKind.GuestCame: Comes((GuestId)e.Index, Pan(e.X), e.Value > 0); break;
                case GameEventKind.GuestActs: Acts(e); break;
                case GameEventKind.GuestHand: Hand(e); break;
                case GameEventKind.GuestMiss: Fx(_bank.stoneDull, 0.4f, 1.2f, 0, Pan(e.X)); break;
                case GameEventKind.GuestHelped: Thanks(); break;
                case GameEventKind.GuestLeft: if (e.Index != (int)GuestId.Sweeper) Stir(_bank.boat, 0.3f, 0.92f, 0, Pan(e.X)); break;
                case GameEventKind.LotusBought: if (e.Value > 0) Fx(_bank.achievement, 0.4f, 1.12f, 1.2f); break;
            }
        }

        // ─── 악보와 조각배 ────────────────────────────────────────────

        void Preview(int code)
        {
            if (Core.Score.IsNote(code)) Fx(At(_bank.song, code - 1), 0.62f, 1, 0.02f, by: Dial.Tune);
        }

        AudioClip Flute(int code)
        {
            int tone = Core.Score.ToneOf(code);
            if (Core.Score.OctaveOf(code) < 2) return At(_bank.flute, tone == (int)Tone.U ? 0 : 1);
            return At(_bank.flute, tone == (int)Tone.Gung ? 2 : tone == (int)Tone.Sang ? 3 : tone == (int)Tone.Gak ? 4 : 5);
        }

        /// <summary>
        /// 악보의 음은 화면의 프레임이 아니라 소리의 시계에 맞춰 낸다. 프레임은 들쭉날쭉해서 그대로 내면 박이 흔들린다.
        /// 화면과 벌어진 만큼은 조금씩 좁히고, 크게 벌어졌으면 새로 맞춘다.
        /// </summary>
        void Song(in GameEvent e)
        {
            double now = AudioSettings.dspTime, beat = e.Value * Core.Score.HalfSeconds, want = now + 0.05;
            double off = want - (_songFrom + beat);
            if (double.IsNaN(off) || System.Math.Abs(off) > 0.12) _songFrom = want - beat;
            else _songFrom += off * 0.08;
            String(e.Index, System.Math.Max(now, _songFrom + beat), G.OldSong ? 0.72f : 0.88f, Pan(e.X));
        }

        /// <summary>되찾은 마디를 호수가 한 번 더 되뇌인다.</summary>
        void Again()
        {
            double at = AudioSettings.dspTime + 0.5;
            for (int k = 0; k < G.PhraseNotes; k++) String(G.PhraseCode(k), at + (G.PhraseTime(k) - G.PhraseTime(0)) * 0.55, 0.63f, (k % 2 == 0 ? -1 : 1) * 0.35f);
            Fx(_bank.unlock, 0.5f, 1, 0, 0, 0.3f);
        }

        // ─── 종이 불러 찾아온 이 ──────────────────────────────────────

        void Comes(GuestId who, float pan, bool known)
        {
            switch (who)
            {
                case GuestId.Sweeper:
                    Fx(At(_bank.targets, 0), 0.5f, 0.82f, 0, pan);
                    break;
                case GuestId.Planter:
                    Stir(_bank.boat, 0.45f, 0.9f, 0, pan);
                    Fx(At(_bank.targets, 1), 0.5f, 0.85f, 0, pan, 1.9f);
                    break;
                case GuestId.Writer:
                    Stir(_bank.boat, 0.6f, 1.04f, 0, pan);
                    Stir(_bank.page, 0.55f, 1, 0, pan, 2.1f);
                    Stir(_bank.lap, 0.32f, 1, 0, pan, 4.1f);
                    break;
                default:
                    if (known) Stir(_bank.collar, 0.3f, 1, 0, pan, 0.2f);
                    else Stir(At(_bank.splash, 0), 0.4f, 1, 0, -0.5f);
                    Stir(_bank.collar, 0.42f, 1.02f, 0, pan, known ? 1.4f : 4.0f);
                    break;
            }
        }

        /// <summary>손님이 한 일. 비질과 다독임, 개가 막대를 문 것이다.</summary>
        void Acts(in GameEvent e)
        {
            float pan = Pan(e.X);
            switch ((GuestId)e.Index)
            {
                // 벗의 비는 낮고 멀게, 손의 비는 높고 가깝게 들려 둘이 갈린다
                case GuestId.Sweeper: Stir(_bank.broom, 0.19f, Random.Range(0.80f, 0.88f), 0, pan); break;
                case GuestId.Planter: Stir(_bank.earth, 0.85f, Random.Range(0.97f, 1.03f), 0, pan); break;
                case GuestId.Dog:
                    if (e.Value > 0) { Stir(_bank.lap, 0.42f, 0.9f, 0, pan); break; }
                    // 개가 뛰어들고, 막대가 날아가 떨어진다
                    Stir(_bank.brush, 0.4f, 1.5f, 0, pan * 0.4f);
                    Stir(At(_bank.splash, 0), 0.5f, Random.Range(0.96f, 1.05f), 0, 0, 0.2f);
                    Stir(At(_bank.splash, 1), 0.4f, 1, 0, pan, 0.74f);
                    break;
            }
        }

        /// <summary>손이 해낸 일. 나무가 자라고 편지가 나아가고 잃어버린 것을 찾을 때마다 음이 한 단씩 오른다.</summary>
        void Hand(in GameEvent e)
        {
            float pan = Pan(e.X);
            double now = AudioSettings.dspTime;
            switch ((GuestId)e.Index)
            {
                case GuestId.Sweeper: Stir(_bank.broom, 0.27f, Random.Range(1.08f, 1.22f), 0.19f, pan); break;
                case GuestId.Planter:
                    int tone = Game.TreeTone((int)e.Value);
                    String(Core.Score.Note(tone, 1), now, 1, pan);
                    String(Core.Score.Note(tone, 0), now, 0.6f, pan);
                    break;
                case GuestId.Writer:
                    float far = Mathf.InverseLerp(G.RaftY, G.BeaconY, e.Y);
                    Stir(_bank.lap, 0.40f, Random.Range(0.94f, 1.06f), 0.2f, pan);
                    String(Core.Score.Note(Game.TreeTone(1 + (int)(far * 4.99f)), 1), now, 0.55f, pan);
                    break;
                default:
                    Stir(_bank.collar, 0.42f, 1, 0, pan);
                    String(Core.Score.Note(Game.TreeTone((int)e.Value * 2 - 1), 1), now + 0.1, 0.9f, pan);
                    break;
            }
        }

        /// <summary>개가 헤엄치는 동안 발로 물을 젓는 소리와 방울이 따라다닌다. 누각에서 멀어질수록 작아진다.</summary>
        void Paddle(float dt)
        {
            if (!_host.Guests.DogSwims || G.GuestWaits) { _paddle = 0.4f; return; }
            _paddle -= dt;
            if (_paddle > 0) return;
            _paddle = 0.52f;
            var at = _host.Guests.DogAt;
            float near = Mathf.Lerp(1, 0.4f, new Vector2(at.x, at.z).magnitude / G.LakeRadius);
            Stir(_bank.lap, 0.26f * near, Random.Range(0.92f, 1.12f), 0, Pan(at.x));
            if (_strokes++ % 3 == 0) Stir(_bank.collar, 0.24f * near, Random.Range(0.97f, 1.03f), 0, Pan(at.x));
        }

        /// <summary>다섯 음을 낮은 것부터 훑어 올린다.</summary>
        void Thanks()
        {
            double at = AudioSettings.dspTime + 0.35;
            for (int k = 0; k < 6; k++) String(k < 5 ? Core.Score.Note(Game.TreeTone(k + 1), 1) : Core.Score.Note(0, 2), at + k * 0.13, 0.62f + 0.04f * k, (k % 2 == 0 ? -1 : 1) * 0.3f);
            Fx(_bank.unlock, 0.5f, 1, 0, 0, 0.5f);
        }

        /// <summary>악보의 줄 하나를 at에 뜯는다. 음을 내는 자리는 연꽃과 함께 쓰지만 크기는 「음악」을 따른다.</summary>
        void String(int code, double at, float volume, float pan)
        {
            var clip = At(_bank.song, code - 1);
            if (clip == null) return;
            int best = 0;
            for (int i = 1; i < NoteVoices; i++) if (_until[i] < _until[best]) best = i;
            var s = _notes[best];
            s.Stop();
            s.clip = clip;
            s.pitch = 1;
            s.panStereo = pan;
            s.volume = volume * _noteLevel * Mathf.Min(1, _duck + 0.25f) * S.music * S.master;
            s.PlayScheduled(at);
            _until[best] = at + clip.length;
        }

        // ─── 연꽃의 음 ────────────────────────────────────────────────

        public void OnNote(in NoteEvent n)
        {
            if (_bank == null || n.Overlap) return;
            if (n.Source == RippleKind.Tap || n.Source == RippleKind.Heavy)
            {
                if (_direct >= 5) return;
                Note(n, AudioSettings.dspTime + 0.012 + _direct * 0.045, 0.50f);
                _direct++;
                return;
            }
            // 이어진 상생과 여운꽃을 먼저 들려준다
            float w = Random.value + n.Streak * 0.16f + (n.Linked ? 0.3f : 0) + (n.Tone == (byte)Tone.Ghost ? 1.5f : 0);
            if (_cues.Count < 24) _cues.Add(new Cue { N = n, Weight = w });
            else
            {
                int k = Random.Range(0, _cues.Count);
                if (_cues[k].Weight < w) _cues[k] = new Cue { N = n, Weight = w };
            }
        }

        void Note(in NoteEvent n, double at, float volume)
        {
            var set = _bank.Tone(n.Tone);
            if (set == null || set.Length == 0) return;
            int oct = Contour[(n.Row % Contour.Length + Contour.Length) % Contour.Length];
            if (n.Streak >= 5 && (n.Row & 1) == 0) oct++;
            var clip = set[Mathf.Clamp(oct, 0, set.Length - 1)];
            int best = 0;
            double oldest = double.MaxValue;
            for (int i = 0; i < NoteVoices; i++)
                if (_until[i] < oldest) { oldest = _until[i]; best = i; }
            double now = AudioSettings.dspTime;
            if (oldest > now + 0.9) return; // 자리가 없으면 갓 난 소리를 끊느니 쉬어 간다
            var s = _notes[best];
            s.Stop();
            s.clip = clip;
            s.pitch = 1;
            s.panStereo = Pan(n.X);
            s.volume = volume * (1 + 0.04f * Mathf.Min(n.Streak, 8)) * _noteLevel * Mathf.Min(1, _duck + 0.25f) * S.sfx * S.master;
            s.PlayScheduled(at);
            _until[best] = at + clip.length;
        }

        void Schedule()
        {
            double now = AudioSettings.dspTime;
            // 가락이 흐르는 동안에는 호수가 그 박에 맞춰 잘게 받친다
            bool sung = G.ScoreHalf >= 0 && !double.IsNaN(_songFrom);
            double step = sung ? Core.Score.HalfSeconds * 0.5 : Beat;
            if (_nextBeat < now) _nextBeat = sung ? _songFrom + System.Math.Ceiling((now + 0.01 - _songFrom) / step) * step : now + 0.02;
            if (_nextBeat - now > 0.05) return;
            int chain = G.Sim.Chain;
            int most = chain < 12 ? 2 : chain < 120 ? 3 : 4;
            float volume = (chain < 12 ? 0.40f : chain < 120 ? 0.32f : 0.26f) * (_host.Started ? 1 : 0.5f) * _hush * (sung ? 0.5f : 1);
            // 연꽃이 빽빽이 울리는 후반일수록 성기게 받쳐야 가락이 묻히지 않는다
            if (sung) most = chain < 120 ? 2 : 1;
            int used = 0;
            for (int k = 0; k < most && _cues.Count > 0; k++)
            {
                int best = 0;
                for (int i = 1; i < _cues.Count; i++) if (_cues[i].Weight > _cues[best].Weight) best = i;
                var c = _cues[best];
                _cues.RemoveAt(best);
                // 같은 박에 같은 음을 겹치지 않는다
                if ((used & (1 << c.N.Tone)) != 0) { k--; continue; }
                used |= 1 << c.N.Tone;
                Note(c.N, _nextBeat + (k == 3 ? step * 0.5 : 0), volume * (k == 0 ? 1 : 0.8f));
            }
            _cues.Clear();
            _nextBeat += step;
        }

        // ─── 이어지는 소리 ────────────────────────────────────────────

        /// <summary>
        /// 웹에서는 긴 소리를 틀 때에야 푼다. 브라우저는 소리를 통째로 풀어서 쥐므로 모두 미리 풀면 수백 MB가 된다.
        /// 다 풀릴 때까지는 거짓이다.
        /// </summary>
        static bool Ready(AudioClip clip)
        {
            if (!Web.On) return true;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip.loadState == AudioDataLoadState.Loaded;
        }

        /// <summary>다 튼 긴 소리를 놓는다.</summary>
        static void Drop(AudioSource s)
        {
            s.Stop();
            if (Web.On && s.clip != null) s.clip.UnloadAudioData();
        }

        static void Turn(Loop l, AudioClip clip, float level, float dt, float seconds)
        {
            if (clip != null && l.Now != clip && Ready(clip))
            {
                (l.A, l.B) = (l.B, l.A);
                // 앞의 교대가 끝나기 전에 또 바뀌면 물러나던 것을 놓는다
                if (l.A.clip != clip) Drop(l.A);
                l.Now = clip;
                l.Mix = 0;
                l.A.clip = clip;
                l.A.Play();
            }
            l.Mix = Mathf.MoveTowards(l.Mix, 1, dt / seconds);
            l.Level = Mathf.MoveTowards(l.Level, level, dt * 0.8f);
            l.A.volume = Mathf.Sin(l.Mix * Mathf.PI * 0.5f) * l.Level;
            l.B.volume = Mathf.Cos(l.Mix * Mathf.PI * 0.5f) * l.Level;
            if (l.Mix >= 1 && l.B.isPlaying) Drop(l.B);
        }

        static void Bed(AudioSource s, float level, float dt, float speed)
        {
            if (level > 0 && !s.isPlaying && !Ready(s.clip)) return;
            s.volume = Mathf.MoveTowards(s.volume, level, dt * speed);
            if (s.volume > 0.001f && !s.isPlaying) s.Play();
            else if (s.volume <= 0.001f && s.isPlaying) Drop(s);
        }

        public void Replaced()
        {
            if (_bank == null) return;
            _ended = _risePending = _bellReady = false;
            _rising = _host.Pavilion.Rising;
            Drop(_dawn);
            _cues.Clear();
            _songFrom = double.NaN;
            // 조금 뒤에 나기로 한 소리는 지난 호수의 것이다
            for (int i = 0; i < FxVoices; i++) if (_starts[i] > Time.unscaledTime) _fx[i].Stop();
            for (int i = 0; i < NoteVoices; i++)
            {
                _notes[i].Stop();
                _until[i] = 0;
            }
        }

        public void Tick(float dt)
        {
            if (_bank == null) return;
            _direct = 0;
            bool busy = _host.Story.Busy;
            int season = Mathf.Clamp(G.SeasonNow, 0, 5);
            // 끝 노래가 다 흐르고 나면 호수는 제 소리로 돌아온다
            if (_ended && !busy && !_dawn.isPlaying) _ended = false;
            var pad = _host.Started || _host.HadSave ? _bank.pads[season] : _bank.title;
            // 브라우저는 처음 누를 때까지 소리를 내지 않고, 그 전에 튼 것은 쌓았다가 한꺼번에 낸다. 풀어만 두고 기다린다.
            // 처음 누르는 것은 대개 「시작」이라, 첫 화면의 음악이 아니라 놀이의 것을 풀어 둔다
            if (!Web.Hears)
            {
                Ready(_bank.pads[season]);
                Ready(_bank.ambience[season]);
                _cues.Clear();
                return;
            }
            _duck = Mathf.MoveTowards(_duck, 1, dt * 0.35f);
            _noteLevel = Mathf.MoveTowards(_noteLevel, _ended ? 0.22f : busy ? 0.45f : 1, dt * 1.2f);
            // 귀로 듣고 맞추는 놀이에서는 호수가 숨을 죽인다. 조각배와 노래를 주고받을 때와 흙을 다독이는 박에 맞출 때다
            _hush = Mathf.MoveTowards(_hush, G.Hushed || G.Playing(GuestId.Planter) ? 0.22f : 1, dt * 1.5f);
            _musicFade = Mathf.MoveTowards(_musicFade, _ended || busy && G.Perm.finished ? 0 : G.Perm.finished ? 0.7f : 1, dt * 0.3f);
            if (_risePending && !_host.Story.Due) { _risePending = false; Fx(_bank.stoneRise, 0.75f); }
            Edges();
            Paddle(dt);

            // 가락이 흐르면 바탕의 음악이 한 걸음 물러난다
            _bed = Mathf.MoveTowards(_bed, G.ScoreHalf >= 0 ? 0.7f : 1, dt * 0.4f);
            float music = S.music * S.master * _duck * _musicFade * _bed * Mathf.Lerp(0.6f, 1, _hush), air = S.ambient * S.master;
            bool fever = G.Run.feverLeft > 0;
            Turn(_pad, pad, music * (fever ? 0.30f : 0.55f), dt, 5f);
            float day = Mathf.Clamp01(_host.Sky.Dawn);
            Turn(_air, _bank.ambience[season], air * (_ended ? 0.25f : 0.55f) * (1 - day), dt, 5f);
            Bed(_fever, fever ? 0.42f * S.music * S.master : 0, dt, fever ? 0.9f : 0.35f);
            Bed(_rain, G.Raining ? 0.36f * air : 0, dt, 0.4f);
            // 해가 뜨면 밤의 소리가 새소리에 자리를 내준다. 끝 노래가 흐르는 동안에는 그 아래에 둔다
            Bed(_morning, day * air * (_dawn.isPlaying ? 0.28f : 0.55f), dt, 0.25f);
            if (_dawn.isPlaying) _dawn.volume = S.music * S.master;
            else if (G.InFinale && !_ended) Ready(_bank.dawn); // 끝 노래는 제때 나야 하니 미리 풀어 둔다

            float charge = _host.Input.Charge;
            if (charge > 0.02f && !_charge.isPlaying && charge < 0.5f) { _charge.time = 0; _charge.Play(); }
            _charge.volume = charge > 0.02f ? 0.5f * S.sfx * S.master : Mathf.MoveTowards(_charge.volume, 0, dt * 6);
            if (charge <= 0.02f && _charge.volume <= 0.001f && _charge.isPlaying) _charge.Stop();

            // 고요에 들수록 귀가 물에 잠긴다
            float dim = Mathf.Max(_host.Sky.Dim, _host.Input.StillHold);
            _clear = Mathf.Lerp(_clear, dim < 0.02f ? 22000 : 22000 * Mathf.Pow(0.028f, dim), 1 - Mathf.Exp(-dt * 8));
            if (_water != null) _water.cutoffFrequency = _clear;
            else Web.Muffle(_clear);
            Schedule();
        }

        /// <summary>사건으로 오지 않고 상태가 바뀌는 순간에 나는 소리.</summary>
        void Edges()
        {
            bool rising = _host.Pavilion.Rising, ready = _host.Started && G.InFinale && G.CanRingBell;
            if (rising && !_rising && _host.Story.Busy) Fx(_bank.pavilionRise, 0.7f);
            // 저절로 사들이느라 종 값 언저리를 오르내려도 거듭 울리지 않게 뜸을 둔다
            if (ready && !_bellReady) Fx(_bank.bellReady, 0.6f, 1, 10f);
            _rising = rising;
            _bellReady = ready;
        }
    }
}
