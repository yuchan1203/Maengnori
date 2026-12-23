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
        int _fxNext;
        readonly List<Cue> _cues = new List<Cue>();
        double _nextBeat;
        int _direct;
        readonly Dictionary<AudioClip, float> _last = new Dictionary<AudioClip, float>();

        sealed class Loop
        {
            public AudioSource A, B;
            public AudioClip Now;
            public float Mix = 1, Level;
        }

        readonly Loop _pad = new Loop(), _air = new Loop();
        AudioSource _fever, _rain, _charge, _dawn;
        AudioLowPassFilter _water;
        float _duck = 1, _noteLevel = 1, _musicFade = 1, _readyAt;
        bool _risePending, _ended;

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
            _water = host.MainCamera.gameObject.AddComponent<AudioLowPassFilter>();
            _water.cutoffFrequency = 22000;
            UiSound.Play = Named;
        }

        void OnDestroy()
        {
            if (UiSound.Play == Named) UiSound.Play = null;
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

        void Fx(AudioClip clip, float volume = 1, float pitch = 1, float gap = 0, float pan = 0, float delay = 0)
        {
            if (clip == null) return;
            if (gap > 0)
            {
                if (_last.TryGetValue(clip, out float at) && Time.unscaledTime - at < gap) return;
                _last[clip] = Time.unscaledTime;
            }
            var s = _fx[_fxNext];
            // 아직 울리는 큰 소리를 끊지 않게 비어 있는 자리를 먼저 찾는다
            for (int k = 0; k < FxVoices && s.isPlaying; k++) s = _fx[(_fxNext + k) % FxVoices];
            _fxNext = (_fxNext + 1) % FxVoices;
            s.clip = clip;
            s.pitch = pitch;
            s.panStereo = pan;
            s.volume = volume * S.sfx * S.master;
            if (delay > 0) s.PlayDelayed(delay);
            else s.Play();
        }

        void Named(string name)
        {
            switch (name)
            {
                case "hover": Fx(_bank.uiHover, 0.5f, 1, 0.03f); break;
                case "click": Fx(_bank.uiClick, 0.7f, 1, 0.03f); break;
                case "deny": Fx(_bank.uiDeny, 0.7f, 1, 0.12f); break;
                case "open": Fx(_bank.uiOpen, 0.9f, 1, 0.05f); break;
                case "close": Fx(_bank.uiClose, 0.8f, 1, 0.05f); break;
                case "buy": Fx(_bank.uiBuy, 0.7f, 1 + Random.Range(-0.03f, 0.05f), 0.055f); break;
                case "brush": Fx(_bank.brush, 0.9f, Random.Range(0.9f, 1.1f), 0.1f); break;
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
                case GameEventKind.Tap: Fx(_bank.tap, 0.62f, Random.Range(0.94f, 1.07f), 0.04f, Pan(e.X)); break;
                case GameEventKind.Heavy: Fx(_bank.heavy, 0.55f + 0.4f * (float)e.Value, 1.06f - 0.1f * (float)e.Value, 0, Pan(e.X)); break;
                case GameEventKind.StoneHit:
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
                case GameEventKind.KoiCalled: Fx(_bank.woodenFish, 0.85f); break;
                case GameEventKind.DrumBeat: Fx(_bank.drum, Mathf.Clamp(0.45f + 0.15f * (float)e.Value, 0, 1)); break;
                case GameEventKind.Lightning: Fx(_bank.thunder, 0.42f, Random.Range(0.88f, 1.1f), 1, Pan(e.X)); break;
                case GameEventKind.SilenceWave: Fx(_bank.silence, 0.5f, 1, 2, Pan(e.X)); break;
                case GameEventKind.StarBought: Fx(_bank.starLit, 0.8f, Random.Range(0.98f, 1.03f), 0.06f); break;
                case GameEventKind.VisitorCaught: Fx(_bank.visitorCatch, 0.85f, 1, 0, Pan(e.X)); break;
                // 다 차 갈수록 높아진다
                case GameEventKind.TargetProgress: Fx(_bank.starLit, 0.28f, 0.9f + 0.6f * Mathf.Clamp01((float)e.Value), 0.05f, Pan(e.X)); break;
                case GameEventKind.TargetDone: Fx(_bank.targetDone, 0.9f, 1, 0, Pan(e.X)); break;
                case GameEventKind.Achievement: Fx(_bank.achievement, 0.5f, 1, 1.2f); break;
                case GameEventKind.ToneUnlocked:
                case GameEventKind.InstrumentUnlocked:
                case GameEventKind.KoanUnlocked:
                case GameEventKind.Enlightened: Fx(_bank.unlock, 0.75f, 1, 3f, 0, 0.4f); break;
                case GameEventKind.BellRung: Fx(_bank.bigBell, 1); _duck = 0.35f; break;
                case GameEventKind.LotusBought: if (e.Value > 0) Fx(_bank.achievement, 0.4f, 1.12f, 1.2f); break;
            }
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
            if (_nextBeat < now) _nextBeat = now + 0.02;
            if (_nextBeat - now > 0.05) return;
            int chain = G.Sim.Chain;
            int most = chain < 12 ? 2 : chain < 120 ? 3 : 4;
            float volume = (chain < 12 ? 0.40f : chain < 120 ? 0.32f : 0.26f) * (_host.Started ? 1 : 0.5f);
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
                Note(c.N, _nextBeat + (k == 3 ? Beat * 0.5 : 0), volume * (k == 0 ? 1 : 0.8f));
            }
            _cues.Clear();
            _nextBeat += Beat;
        }

        // ─── 이어지는 소리 ────────────────────────────────────────────

        static void Turn(Loop l, AudioClip clip, float level, float dt, float seconds)
        {
            if (clip != null && l.Now != clip)
            {
                (l.A, l.B) = (l.B, l.A);
                l.Now = clip;
                l.Mix = 0;
                l.A.clip = clip;
                l.A.Play();
            }
            l.Mix = Mathf.MoveTowards(l.Mix, 1, dt / seconds);
            l.Level = Mathf.MoveTowards(l.Level, level, dt * 0.8f);
            l.A.volume = Mathf.Sin(l.Mix * Mathf.PI * 0.5f) * l.Level;
            l.B.volume = Mathf.Cos(l.Mix * Mathf.PI * 0.5f) * l.Level;
            if (l.Mix >= 1 && l.B.isPlaying) l.B.Stop();
        }

        static void Bed(AudioSource s, float level, float dt, float speed)
        {
            s.volume = Mathf.MoveTowards(s.volume, level, dt * speed);
            if (s.volume > 0.001f && !s.isPlaying) s.Play();
            else if (s.volume <= 0.001f && s.isPlaying) s.Stop();
        }

        public void Replaced()
        {
            if (_bank == null) return;
            _ended = _risePending = false;
            _dawn.Stop();
            _cues.Clear();
        }

        public void Tick(float dt)
        {
            if (_bank == null) return;
            _direct = 0;
            bool busy = _host.Story.Busy;
            _duck = Mathf.MoveTowards(_duck, 1, dt * 0.35f);
            _noteLevel = Mathf.MoveTowards(_noteLevel, _ended ? 0.22f : busy ? 0.45f : 1, dt * 1.2f);
            _musicFade = Mathf.MoveTowards(_musicFade, _ended || G.Perm.finished ? 0 : 1, dt * 0.3f);
            if (_risePending && !_host.Story.Due) { _risePending = false; Fx(_bank.stoneRise, 0.75f); }

            int season = Mathf.Clamp(G.Perm.act, 0, 5);
            float music = S.music * S.master * _duck * _musicFade, air = S.ambient * S.master;
            bool fever = G.Run.feverLeft > 0;
            Turn(_pad, _host.Started || _host.HadSave ? _bank.pads[season] : _bank.title, music * (fever ? 0.30f : 0.55f), dt, 5f);
            Turn(_air, _bank.ambience[season], air * (_ended ? 0.25f : 0.55f), dt, 5f);
            Bed(_fever, fever ? 0.42f * S.music * S.master : 0, dt, fever ? 0.9f : 0.35f);
            Bed(_rain, G.Raining ? 0.36f * air : 0, dt, 0.4f);
            if (_dawn.isPlaying) _dawn.volume = S.music * S.master;

            float charge = _host.Input.Charge;
            if (charge > 0.02f && !_charge.isPlaying && charge < 0.5f) { _charge.time = 0; _charge.Play(); }
            _charge.volume = charge > 0.02f ? 0.5f * S.sfx * S.master : Mathf.MoveTowards(_charge.volume, 0, dt * 6);
            if (charge <= 0.02f && _charge.volume <= 0.001f && _charge.isPlaying) _charge.Stop();

            // 고요에 들수록 귀가 물에 잠긴다
            float dim = Mathf.Max(_host.Sky.Dim, _host.Input.StillHold);
            _water.cutoffFrequency = Mathf.Lerp(_water.cutoffFrequency, dim < 0.02f ? 22000 : 22000 * Mathf.Pow(0.028f, dim), 1 - Mathf.Exp(-dt * 8));
            Schedule();
        }
    }
}
