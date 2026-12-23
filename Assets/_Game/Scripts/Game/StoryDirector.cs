using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Maengnori.Core;
using Maengnori.UI;

namespace Maengnori
{
    /// <summary>돌이 깨지고, 계절이 바뀌고, 밤이 끝나는 순간의 연출. 차례로 하나씩만 보여 준다.</summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        GameHost _host;
        GameUi _ui;
        readonly Queue<IEnumerator> _queue = new Queue<IEnumerator>();
        bool _running, _skip, _lock;
        float _dawnRate = 1;

        /// <summary>연출이 화면을 잡고 있다. 이때는 물을 두드릴 수 없다.</summary>
        public bool Busy { get; private set; }
        /// <summary>연출이 진행 중이거나 차례를 기다리고 있다. 다음 돌은 그 뒤에 솟는다.</summary>
        public bool Due => Busy || _queue.Count > 0;
        /// <summary>연출이 바라는 어둠(0~1).</summary>
        public float Dim { get; private set; }

        Game G => _host.Game;

        public void Init(GameHost host)
        {
            _host = host;
            _ui = host.Ui;
        }

        public void Skip() { if (!_lock) _skip = true; }

        void Enqueue(IEnumerator e)
        {
            _queue.Enqueue(e);
            if (!_running) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            _running = true;
            while (_queue.Count > 0)
            {
                // 붓을 들고 있거나 창을 보고 있으면 손을 뗄 때까지 기다린다
                while (_ui.AnyScreen || _host.Input.BrushOn || _host.Input.StillOn) yield return null;
                yield return _queue.Dequeue();
            }
            _running = false;
        }

        public void StopAll()
        {
            StopAllCoroutines();
            _queue.Clear();
            _running = _skip = _lock = false;
            _host.Slow = 1;
            Dim = 0;
            Leave();
            _ui.Story.Clear_();
        }

        IEnumerator Wait(float seconds)
        {
            _skip = false;
            for (float t = 0; t < seconds && !_skip; t += Time.unscaledDeltaTime) yield return null;
            _skip = false;
        }

        IEnumerator Hold(float seconds)
        {
            _lock = true;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            _lock = false;
            _skip = false;
        }

        void Enter()
        {
            Busy = true;
            _host.Input.Drop();
            _ui.Cinema(true);
        }

        void Leave()
        {
            Busy = false;
            _ui.Story.Skippable(false);
            _ui.Cinema(false);
        }

        // ─── 사건 ─────────────────────────────────────────────────────

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.StoneBroken:
                    StartCoroutine(Slowdown());
                    if (e.Index < Content.StonesPerAct - 1) Enqueue(StoneBroken(G.Perm.act, e.Index));
                    break;
                case GameEventKind.ActCleared:
                    // 자리를 고르던 고요보다 계절이 먼저 끝났다
                    _host.Input.CancelStill();
                    Enqueue(ActCleared(e.Index));
                    break;
                case GameEventKind.BellRung:
                    if (e.Index < Content.BellCount) StartCoroutine(Bell(e.Index));
                    break;
                case GameEventKind.Ending: Enqueue(Ending()); break;
            }
        }

        IEnumerator Slowdown()
        {
            if (Busy || G.Data.settings.reduceMotion) yield break;
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                _host.Slow = Mathf.Lerp(0.12f, 1, Mathf.SmoothStep(0, 1, (t - 0.35f) / 0.75f));
                yield return null;
            }
            _host.Slow = 1;
        }

        /// <summary>종각을 비춘 뒤 두루마리를 펴고, 돌이 삼켰던 말 한 마디를 그림과 함께 보여 준다.</summary>
        IEnumerator Reveal(int act, int index)
        {
            var def = Content.Acts[act];
            _host.Cam.Cut(Shot.Pavilion, false, 1.7f);
            _host.Pavilion.Retarget();
            _ui.Story.Skippable(true);
            yield return Wait(1.5f);
            _ui.Story.Paint(act, index);
            yield return Wait(1.7f);
            _ui.Story.Line(def.Epitaph[index], Num.Mult(def.StoneMult));
            yield return Wait(5.2f);
            _ui.Story.HideLine();
            _ui.Story.RollUp();
        }

        IEnumerator StoneBroken(int act, int index)
        {
            Enter();
            yield return Hold(1.0f);
            yield return Reveal(act, index);
            _host.Cam.Cut(Shot.Play, false, 1.6f);
            yield return Wait(0.5f);
            Leave();
        }

        /// <summary>막을 마친 연출이 끝나기 전에 꺼진 저장을 이어서 보여 준다.</summary>
        public void ResumeActClear() => Enqueue(ActCleared(G.Perm.act));

        IEnumerator ActCleared(int index)
        {
            Enter();
            yield return Hold(1.2f);
            yield return Reveal(index, Content.StonesPerAct - 1);
            yield return Wait(0.7f);
            _ui.Story.Skippable(false);

            int koan = -1;
            _ui.Still.ForAct(k => koan = k);
            _ui.Open(_ui.Still);
            while (koan < 0) yield return null;

            _ui.Story.Veil(1, 1.4f);
            yield return Hold(1.6f);
            G.AdvanceAct(koan);
            _host.Sky.SetSeason(G.Perm.act, true);
            _host.Cam.Cut(Shot.Season, true);
            _ui.Toasts.ClearAll();
            yield return Hold(0.3f);
            _ui.Story.Veil(0, 2.6f);
            _ui.Story.Big(Signs.Season(G.Perm.act), G.Act.Season);
            _ui.Story.Skippable(true);
            yield return Wait(4.2f);
            _ui.Story.HideBig();
            _host.Cam.Cut(Shot.Play, false, 2.6f);
            yield return Wait(1.2f);
            Leave();
            _host.Save();
        }

        // ─── 처음 ─────────────────────────────────────────────────────

        public void PlayIntro() => Enqueue(Intro());

        IEnumerator Intro()
        {
            Enter();
            _host.Cam.Cut(Shot.Title, false, 0.5f);
            _ui.Story.Skippable(true);
            Dim = 0.55f;
            yield return Wait(1.2f);
            string[] lines = { "천 년째 밤이다.", "종 하나가 가라앉아 있다.", "방금, 작은 소리가 닿았다." };
            for (int i = 0; i < lines.Length; i++)
            {
                _ui.Story.Line(lines[i]);
                if (i == 2)
                {
                    Dim = 0;
                    // 이야기가 가리키는 그 소리를 실제로 울린다
                    var s = G.Sim;
                    if (s.Count > 0) G.Tap(s.X[0], s.Y[0]);
                }
                yield return Wait(3.4f);
                _ui.Story.HideLine();
                yield return Wait(0.9f);
            }
            G.Perm.introSeen = true;
            _host.Cam.Cut(Shot.Play, false, 3.4f);
            _ui.Story.Big(Signs.Season(0), Content.Acts[0].Season);
            yield return Wait(2.8f);
            _ui.Story.HideBig();
            Leave();
        }

        // ─── 고요 ─────────────────────────────────────────────────────

        public void PlayStill(float x, float y, int koan) => Enqueue(Still(x, y, koan));

        IEnumerator Still(float x, float y, int koan)
        {
            Enter();
            Dim = 1;
            UiSound.Play?.Invoke("still");
            var sim = G.Sim;
            Color c = Palette.Lin(Palette.Tones[5]);
            // 연꽃마다 빛이 하나씩 떠올라 여운이 된다
            int n = Mathf.Min(sim.Count, 420);
            for (int i = 0; i < n; i++)
            {
                int j = i * sim.Count / Mathf.Max(1, n);
                var at = new Vector3(sim.X[j], 0.25f, sim.Y[j]);
                var to = new Vector3((x - at.x) * 0.20f, Random.Range(0.8f, 2.2f), (y - at.z) * 0.20f);
                _host.Lake.Mote(at, to, Color.Lerp(c, Palette.Lin(Palette.Tones[sim.ToneOf[j] % 6]), 0.5f) * 2f, Random.Range(0.09f, 0.16f), Random.Range(1.2f, 2.4f));
            }
            double gain = G.AfterglowGain;
            if (gain >= 1) _host.Lake.Flash(new Vector3(x, 0.4f, y), 4f, c * 2.2f, 1.2f);
            // 호수가 천천히 멎는다. 멎은 동안에는 돌이 깨지거나 울림이 더 쌓이지 않는다
            _lock = true;
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                _host.Slow = 1 - Mathf.SmoothStep(0, 1, t / 1.1f);
                yield return null;
            }
            _host.Slow = 0;
            _ui.Story.Veil(1, 0.9f);
            yield return Hold(1.0f);
            gain = G.AfterglowGain;
            bool passed = G.Still(x, y, koan);
            _host.Slow = 1;
            Dim = 0;
            if (!passed)
            {
                // 멎기 직전에 마지막 돌이 깨졌다. 밤은 그대로 두고 막을 마치는 이야기로 넘긴다
                _ui.Story.Veil(0, 0.6f);
                Leave();
                yield break;
            }
            _host.Cam.Cut(Shot.Night, true);
            yield return Hold(0.2f);
            _ui.Story.Veil(0, 1.6f);
            _ui.Story.Skippable(true);
            var def = Content.Koans[koan];
            _ui.Story.Big(Sign.Night, (G.Perm.nights + 1).ToString(),
                gain >= 1 ? new Worth(Sign.Glow, "big__bit", 40).Of(Palette.Tones[5]).Set("+" + Num.Format(gain)) : null,
                koan > 0 ? new Worth(Boons.Of(def.Gain), "big__bit", 40).Of(Palette.Gold).Set(def.Name) : null);
            yield return Wait(2.9f);
            _ui.Story.HideBig();
            _host.Cam.Cut(Shot.Play, false, 2f);
            yield return Wait(0.8f);
            Leave();
            _host.Save();
        }

        // ─── 제야 ─────────────────────────────────────────────────────

        int _bellShown;

        IEnumerator Bell(int n)
        {
            // 지난밤이 남긴 여운꽃에서 풍등이 하나씩 오른다
            var ghosts = G.Perm.ghosts;
            Vector3 at;
            if (ghosts.Count > 0)
            {
                var g = ghosts[(n - 1) % ghosts.Count];
                at = new Vector3(g.x * G.LakeRadius, 0.6f, g.y * G.LakeRadius);
            }
            else at = Quaternion.Euler(0, n * 137.5f, 0) * new Vector3(0, 0.6f, G.LakeRadius * 0.6f);
            _host.Creatures.ReleaseLantern(at, Color.Lerp(Palette.Lin(0xFFB45A), Palette.Lin(Palette.Tones[n % 5]), 0.35f), 0.4f, 1.5f);
            while (Busy) yield return null;
            _bellShown = n;
            _ui.Story.Line(Content.BellLines[n - 1], "", n - 1);
            for (float t = 0; t < 5.2f; t += Time.unscaledDeltaTime)
            {
                if (_bellShown != n) yield break;
                yield return null;
            }
            _ui.Story.HideLine();
        }

        IEnumerator Ending()
        {
            _bellShown = -1;
            Enter();
            _ui.Story.HideLine();
            _ui.Toasts.ClearAll();
            _host.Save();
            yield return Hold(1.6f);
            _ui.Story.Line(Content.BellLines[Content.BellCount - 1], "", Content.BellCount - 1);
            yield return Hold(4.6f);
            _ui.Story.HideLine();
            // 아리랑 첫 절은 풍등과, 둘째 절은 해돋이와 함께 간다
            UiSound.Play?.Invoke("dawn");
            _host.Cam.Cut(Shot.Ending, false, 5f);
            ReleaseAll();
            yield return Hold(8f);
            _ui.Story.Skippable(true);
            _ui.Story.Line("이름들이 물 위로 떠오른다.");
            yield return Wait(6f);
            _ui.Story.HideLine();
            yield return Wait(5f);
            _ui.Story.Line("종소리가 그치면 해가 뜬다.");
            yield return Wait(5.5f);
            _ui.Story.HideLine();
            yield return Wait(8.5f);
            StartCoroutine(Sunrise(20));
            _ui.Story.Day(true);
            _host.Cam.Cut(Shot.Sunrise, false, 7f);
            yield return Wait(17f);
            // 건너뛰면 해도 서둘러 뜬다. 먹빛 글씨가 밤하늘에 묻히지 않게 다 밝은 뒤에 적는다
            if (_host.Sky.Dawn < 0.9f) _dawnRate = 12;
            while (_host.Sky.Dawn < 0.9f) yield return null;
            _ui.Story.Line("약속은 지켜졌다.");
            yield return Wait(6f);
            _ui.Story.HideLine();
            yield return Wait(9f);
            _ui.Story.BigLogo();
            yield return Wait(6.5f);
            _ui.Story.HideBig();
            yield return Wait(2f);
            _ui.Story.Skippable(false);
            _ui.Open(_ui.Ending);
            Busy = false;
        }

        void ReleaseAll()
        {
            Color warm = Palette.Lin(0xFFB45A);
            var ghosts = G.Perm.ghosts;
            for (int i = 0; i < ghosts.Count; i++)
                _host.Creatures.ReleaseLantern(new Vector3(ghosts[i].x * G.LakeRadius, 0.5f, ghosts[i].y * G.LakeRadius), Color.Lerp(warm, Palette.Lin(Palette.Tones[5]), 0.35f), 0.5f + i * 0.22f, 1.6f);
            var sim = G.Sim;
            int n = Mathf.Min(300, sim.Count);
            for (int i = 0; i < n; i++)
            {
                int j = i * sim.Count / Mathf.Max(1, n);
                _host.Creatures.ReleaseLantern(new Vector3(sim.X[j], 0.4f, sim.Y[j]), Color.Lerp(warm, Palette.Lin(Palette.Tones[sim.ToneOf[j] % 6]), 0.28f), 3f + Random.value * 24f, Random.Range(0.8f, 1.25f));
            }
        }

        IEnumerator Sunrise(float seconds)
        {
            _dawnRate = 1;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime * _dawnRate)
            {
                _host.Sky.Dawn = Mathf.SmoothStep(0, 1, t / seconds);
                yield return null;
            }
            _host.Sky.Dawn = 1;
        }

        /// <summary>끝을 본 저장을 다시 열었을 때.</summary>
        public void PlayAfter() => Enqueue(After());

        IEnumerator After()
        {
            Enter();
            _ui.Story.Day(true);
            _host.Cam.Cut(Shot.Sunrise, false, 4f);
            yield return Wait(3.2f);
            _ui.Open(_ui.Ending);
            Busy = false;
        }
    }
}
