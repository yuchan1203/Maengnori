using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>놀이하는 동안 늘 보이는 것: 울림, 계절과 침묵석, 맥, 악기, 도구. 호수 위에 바로 떠 놓은 탁본 글씨다.</summary>
    public sealed class Hud : VisualElement
    {
        /// <summary>계절이 바뀌면 그 계절의 돌을 깨는 법이 한동안 흰 칸에 적힌다.</summary>
        const float FreshSeconds = 16;
        const float StoneHigh = 42;

        readonly GameUi _ui;
        readonly GameHost _host;
        Game G => _host.Game;

        Label _echo, _rate, _pulseName, _pulseMult, _bellNext, _bellCost, _bellWait;
        VisualElement _echoBox, _stats, _stone, _stoneTable, _called, _rule, _pulse, _core, _finale, _bell, _bellFill, _bellSeal, _bellKey, _pulseSeal, _pulseKey;
        BrushName _season;
        Down _ruleA, _ruleB;
        KeepsakeGrid _names;
        Label _namesCount;
        PulseWave _wave;
        Jeonggan _tools, _band;
        readonly Stat _chain = new Stat("연쇄"), _streakBox = new Stat(Words.Streak), _wind = new Stat("순풍"), _koan = new Stat("화두"), _breath = new Stat("숨");
        readonly Breaths _breaths = new Breaths();
        readonly VisualElement[] _slots = new VisualElement[4], _slotSeals = new VisualElement[4], _stoneCells = new VisualElement[Content.StonesPerAct], _stoneFills = new VisualElement[Content.StonesPerAct];
        readonly Label[] _stonePct = new Label[Content.StonesPerAct];
        VisualElement _toolBrush, _toolSky, _toolStill, _toolScore, _toolPrint, _toolSet, _toolEnd;
        bool _day;
        float _slow, _stoneFlash, _pulseFlash, _fresh, _spend;
        int _streak, _act = -1;
        float _streakAge = 99;

        /// <summary>시범 손이 짚을 것들.</summary>
        public VisualElement ToolBrush => _toolBrush;
        public VisualElement ToolStill => _toolStill;
        public VisualElement ToolSky => _toolSky;
        public VisualElement ToolScore => _toolScore;
        public VisualElement PulseCore => _core;
        public VisualElement BellButton => _bell;
        /// <summary>계절의 이름이 걸리는 자리. 크게 걸렸던 이름이 여기로 내려앉는다.</summary>
        public VisualElement SeasonName => _season;

        /// <summary>지금 걸려 있는 효과 하나. 이름과 값을 한 줄로 적는다.</summary>
        sealed class Stat : VisualElement
        {
            readonly Label _v;

            public Stat(string name)
            {
                pickingMode = PickingMode.Position;
                AddToClassList("stat");
                Add(Ui.Text(name, "stat__k"));
                Add(_v = Ui.Text("", "stat__v"));
            }

            public void Set(bool on, string v = "")
            {
                this.Show(on);
                if (!on) return;
                _v.Set(v);
                _v.Show(v != "");
            }
        }

        /// <summary>모아 칠 수 있는 숨. 하나가 점 하나이고, 돌아오는 중인 것은 그만큼만 차 있다.</summary>
        sealed class Breaths : VisualElement
        {
            const float R = 6, Step = 18;
            int _max = -1;
            float _v;

            public Breaths()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("breaths");
                generateVisualContent += Draw;
            }

            public void Set(float v, int max)
            {
                // 막 다 찬 숨은 달라진 폭이 작아도 다시 그린다. 넘기면 덜 찬 모습으로 남는다
                if (_max == max && Mathf.Floor(_v) == Mathf.Floor(v) && Mathf.Abs(_v - v) < 0.02f) return;
                if (_max != max) style.width = max * Step;
                _max = max;
                _v = v;
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                for (int i = 0; i < _max; i++)
                {
                    var c = new Vector2((i + 0.5f) * Step, contentRect.height * 0.5f);
                    float k = Mathf.Clamp01(_v - i);
                    p.lineWidth = 1.8f;
                    p.strokeColor = k >= 1 ? Palette.Mark : Palette.MarkFaint;
                    p.BeginPath();
                    p.Arc(c, R, 0, 360);
                    p.Stroke();
                    if (k <= 0) continue;
                    p.fillColor = k >= 1 ? Palette.Mark : Palette.MarkFaint;
                    p.BeginPath();
                    p.MoveTo(c);
                    p.Arc(c, k >= 1 ? R : R - 1.5f, -90, -90 + 359.9f * k);
                    p.ClosePath();
                    p.Fill();
                }
            }
        }

        public Hud(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill hud");
            Add(_back);
            BuildEcho();
            BuildSeason();
            BuildPulse();
            BuildTools();
            BuildFinale();
        }

        // ─── 글 뒤의 먹 ───────────────────────────────────────────────

        // 달빛이 비친 물 위에서도 읽히게 글 뒤에 먹을 번지게 한다. 먹이 옆의 글을 덮지 않게 모두 맨 뒤의 한 겹에 모은다
        readonly VisualElement _back = Ui.Box("fill");
        readonly List<(InkWash wash, Vector4 reach, VisualElement[] of)> _washes = new List<(InkWash, Vector4, VisualElement[])>();

        /// <param name="reach">글의 왼쪽, 위, 오른쪽, 아래로 번지는 폭.</param>
        void Under(Vector4 reach, params VisualElement[] of)
        {
            var wash = new InkWash(Ink.A(Palette.Shade, 0.80f));
            wash.AddToClassList("hud__wash");
            _back.Add(wash);
            _washes.Add((wash, reach, of));
        }

        bool Seen(VisualElement e)
        {
            for (; e != null && e != this; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return e == this;
        }

        void Spread()
        {
            foreach (var (wash, reach, of) in _washes)
            {
                float x0 = float.MaxValue, y0 = x0, x1 = float.MinValue, y1 = x1;
                foreach (var e in of)
                {
                    if (!Seen(e)) continue;
                    var r = this.WorldToLocal(e.worldBound);
                    if (!(r.width > 1)) continue;
                    x0 = Mathf.Min(x0, r.xMin);
                    y0 = Mathf.Min(y0, r.yMin);
                    x1 = Mathf.Max(x1, r.xMax);
                    y1 = Mathf.Max(y1, r.yMax);
                }
                wash.Show(x1 > x0);
                if (x1 <= x0) continue;
                wash.style.left = x0 - reach.x;
                wash.style.top = y0 - reach.y;
                wash.style.width = x1 - x0 + reach.x + reach.z;
                wash.style.height = y1 - y0 + reach.y + reach.w;
            }
        }

        // ─── 위: 울림 ─────────────────────────────────────────────────

        void BuildEcho()
        {
            _breath.Add(_breaths);
            _stats = Ui.Box("stats", _chain, _streakBox, _wind, _breath, _koan);
            _ui.Tip.Attach(_chain, Side.Below, t => t.Name("연쇄").Play(Scene.Ensemble).Note("3초 안에 함께 울린 연꽃이 많을수록 커진다")
                .Say(Words.Now, Num.LiveMult(G.Sim.ChainMult)).Say("가장 길게", Num.Format(G.Stats.bestChain)));
            _ui.Tip.Attach(_streakBox, Side.Below, StreakTip);
            _ui.Tip.Attach(_wind, Side.Below, t => t.Name("순풍").Play(Scene.Guest).Note("손님이 두고 간 바람. 모든 울림이 커진다"));
            _ui.Tip.Attach(_breath, Side.Below, t => t.Name("숨").Play(Scene.Heavy).Note("길게 눌러 모아 치면 하나를 쓴다").Say("돌아오는 데", Num.Seconds(G.BreathSeconds)));
            _ui.Tip.Attach(_koan, Side.Below, t => StillScreen.Explain(t, G, G.Run.koan));
            Add(_echoBox = Ui.Box("echo",
                Ui.Box("echo__line", _echo = Ui.Text("0", "echo__value")).Rubbed(Rub.Big, 11),
                Ui.Box("echo__line", _rate = Ui.Text("", "echo__rate")).Rubbed(Rub.Small, 12),
                _stats.Rubbed(Rub.Small, 13)));
            Under(new Vector4(260, 110, 260, 80), _echo, _rate, _stats);
        }

        void StreakTip(Tip t)
        {
            t.Name(Words.Streak, _streak > 0 ? _streak + "단" : "").Play(G.LoopClosed ? Scene.Loop : Scene.Harmony).Note("궁 상 우 각 치 차례로 이어 울릴 때마다 한 단씩 오른다");
            t.Say("한 단마다", Num.Mult(G.P.StreakBase)).Say("가장 높이", G.P.StreakCap + "단").Say("내 기록", G.Stats.bestStreak + "단");
            if (G.P.LoopBonus > 1) t.Say("한 바퀴를 돌면", Num.Mult(G.P.LoopBonus));
        }

        // ─── 왼쪽 위: 계절과 침묵석 ───────────────────────────────────

        void BuildSeason()
        {
            _season = new BrushName(23);
            _season.AddToClassList("season__name");
            var table = new Jeonggan(21, new[] { 50f }, Jeonggan.Even(Content.StonesPerAct, StoneHigh), afloat: true);
            for (int i = 0; i < _stoneCells.Length; i++)
                _stoneCells[i] = Ui.Box("stone__cell", _stoneFills[i] = Ui.Box("stone__fill"), _stonePct[i] = Ui.Text("", "stone__pct"));
            table.Put(_stoneCells);
            _stoneTable = table;
            _rule = Ui.Box("rule", _ruleB = new Down("rule__line", 25), _ruleA = new Down("rule__line", 25)).Rubbed(Rub.Small, 22);
            // 제야에는 돌 대신 서른세 사람의 칸이 놓인다
            var names = new Jeonggan(24, Jeonggan.Even(KeepsakeGrid.Cols, KeepsakeGrid.Cell), Jeonggan.Even(KeepsakeGrid.Rows, KeepsakeGrid.Cell), afloat: true);
            names.Insert(1, (_names = new KeepsakeGrid()).Rubbed(Rub.Small, 25));
            _called = Ui.Box("called", names, (_namesCount = Ui.Text("", "called__n")).Rubbed(Rub.Small, 26));
            _stone = Ui.Box("stone", _stoneTable, _rule, _called);
            _stone.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_stone, Side.Right, StoneTip);
            Add(Ui.Box("season", _season, _stone));
            Under(new Vector4(150, 110, 120, 90), _season, _stone);
        }

        void StoneTip(Tip t)
        {
            if (G.InFinale)
            {
                t.Name("제야의 종", G.Perm.bell + " / " + Content.BellCount).Note("한 번 칠 때마다 한 사람을 부른다").Say("칠 때마다 모든 울림", Num.Mult(Game.BellMult));
                if (G.Perm.bell < Content.BellCount) t.Say("이번에 남는 여운", "+" + Num.Format(G.BellAfterglow(G.Perm.bell + 1)));
                return;
            }
            t.Name(Words.Stone, G.Perm.stones + " / " + Content.StonesPerAct).Play(Scenes.Rule(G.Act.StoneRule)).Note(Words.Rule(G.Act.StoneRule) + " " + Words.Works);
            t.Say("깨면 모든 울림", Num.Mult(G.Act.StoneMult));
            if (!G.StoneActive) return;
            t.Say("남은 힘", Num.Format(G.Perm.stoneHp));
            string wait = G.StonePowerRate > 0 ? Num.Wait(G.Perm.stoneHp / G.StonePowerRate) : "";
            if (wait != "") t.Say("이대로라면", wait);
        }

        // ─── 아래 가운데: 맥과 악기 ───────────────────────────────────

        void BuildPulse()
        {
            _wave = new PulseWave();
            _wave.AddToClassList("pulse__wave");
            var line = Ui.Box("pulse__line", _pulseSeal = new Seal("pulse__seal", 3), _pulseName = Ui.Text(Boons.Fever, "pulse__name"), _pulseMult = Ui.Text("", "pulse__name"), _pulseKey = Ui.Text("스페이스", "pulse__key"));
            _core = Ui.Box("pulse__core", line.Rubbed(Rub.Small, 31), _wave.Rubbed(Rub.Line, 32));
            _core.Press(() => { if (!G.ReleasePulse()) UiSound.Deny(); });
            _ui.Tip.Attach(_core, Side.Above, t =>
            {
                t.Name(Boons.Fever).Play(G.Stats.fevers > 0 ? Scene.Fever : Scene.Overlap).Note("겹친 물결에 맥이 찬다. 모아서 터뜨릴수록 크다");
                t.Say("한 칸", Num.Mult(G.FeverMultAt(1))).Say("두 칸", Num.Mult(G.FeverMultAt(2))).Say("세 칸", Num.Mult(G.FeverMultAt(3))).Say("이어지는 시간", Num.Seconds(G.FeverSeconds));
            });
            _band = KeyCell.Table(33, 4);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                _slots[i] = KeyCell.Put(_band, (i + 1).ToString(), Content.Instruments[i].Name, out var seal);
                _slotSeals[i] = seal;
                _slots[i].Press(() => Play(k), () => G.CanPlay(k));
                _ui.Tip.Attach(_slots[i], Side.Above, t =>
                {
                    t.Name(Content.Instruments[k].Name).Play(Scenes.Of((InstrumentId)k)).Note(Words.Play((InstrumentId)k));
                    if (!G.Perm.finished) t.Say("쓰는 맥", Num.Percent(Content.Instruments[k].PulseCost));
                });
                _slots[i].RegisterCallback<PointerEnterEvent>(_ => _spend = (float)Content.Instruments[k].PulseCost);
                _slots[i].RegisterCallback<PointerLeaveEvent>(_ => _spend = 0);
            }
            Add(_pulse = Ui.Box("pulse", Ui.Box("pulse__in", _core, _band)));
            Under(new Vector4(80, 50, 80, 70), _core, _band);
            // 글씨 뒤에는 한 번 더 깐다. 물결 위쪽의 꽃빛이 가장 밝다
            Under(new Vector4(110, 40, 110, 50), _pulseName, _pulseMult, _pulseKey);
        }

        public void Play(int i)
        {
            if (!G.InstrumentUnlocked(i)) return;
            if (!G.PlayInstrument(i)) UiSound.Deny();
            else if (i == 0) UiSound.Play?.Invoke("chime");
        }

        // ─── 왼쪽 아래: 도구 ──────────────────────────────────────────

        VisualElement Tool(string word, string key, Action act, Action<Tip> tip)
        {
            var t = KeyCell.Put(_tools, key, word, out var seal);
            t.Press(act);
            t.userData = seal;
            if (tip != null) _ui.Tip.Attach(t, Side.Above, tip);
            return t;
        }

        void BuildTools()
        {
            _tools = KeyCell.Table(41, 7);
            _toolBrush = Tool(Boons.Brush, "B", () => _ui.Input.ToggleBrush(), t => t.Name(Boons.Brush).Play(Scene.Path).Note("길을 그으면 연꽃이 그 길로 옮겨 온다"));
            _toolScore = Tool(Words.Tune, "D", () => _ui.ToggleScore(), t => t.Name(Words.Tune).Play(Scene.Song).Note("칸에 음을 적으면 호수가 그대로 울린다"));
            _toolStill = Tool(Boons.Still, "Q", () => _ui.Toggle(_ui.Still), t => t.Name(Boons.Still).Play(Scene.Rest).Note("모은 것을 내려놓고 여운을 얻는다").Say("얻을 여운", "+" + Num.Format(G.AfterglowGain)));
            _toolSky = Tool(Boons.Sky, "S", () => _ui.Toggle(_ui.Sky), t => t.Name(Boons.Sky).Play(Scene.Kindle).Note("여운으로 별자리를 켠다").Say("가진 여운", Num.Format(G.Perm.afterglow)).Say("켠 별", Content.LitStars(G) + " / " + Content.Stars.Length));
            Tool("업적", "A", () => _ui.Toggle(_ui.Feats), t => t.Name("업적").Say(Words.AllEcho, Num.Mult(G.AchievementMult)));
            _toolPrint = Tool(Words.Print, "P", () => _ui.TogglePrint(), t => t.Name(Words.Print).Note("지금 보이는 호수를 종이에 뜬다"));
            _toolSet = Tool("설정", "Esc", () => _ui.Toggle(_ui.Settings), null);
            _toolEnd = Tool("맺음", "Esc", () => _ui.Open(_ui.Ending), null);
            Add(Ui.Box("tools", _tools));
            Under(new Vector4(90, 60, 70, 80), _tools);
        }

        // ─── 제야의 종 ────────────────────────────────────────────────

        void BuildFinale()
        {
            var table = new Jeonggan(51, new[] { 132f, 250 }, new[] { 74f }, afloat: true);
            table.Put(Ui.Box("bell__next", _bellNext = Ui.Text("", "bell__n"), Ui.Text(Words.NthBell, "bell__nth")));
            table.Put(Ui.Box("bell__do", _bellSeal = new Seal("bell__seal", 2), _bellCost = Ui.Text("", "bell__cost"), _bellWait = Ui.Text("", "bell__wait"), _bellKey = Ui.Text("엔터", "bell__key"), _bellFill = Ui.Box("price__fill")));
            _bell = Ui.Box("bell", table);
            Under(new Vector4(130, 70, 130, 60), _bell);
            _bell.Press(() => G.RingBell(), () => G.CanRingBell);
            Add(_finale = Ui.Box("finale", _bell));
        }

        /// <summary>저장을 새로 열었다. 앞 판에서 울리던 것과 이어 온 수를 지운다.</summary>
        public void Forget()
        {
            _act = -1;
            _streak = 0;
            _streakAge = 99;
            _slow = _stoneFlash = _pulseFlash = _fresh = _spend = 0;
        }

        public void OnEvent(in GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.StoneHit: _stoneFlash = 0.12f; break;
                case GameEventKind.FeverReady: _pulseFlash = 0.6f; break;
            }
        }

        public void OnNote(in NoteEvent n)
        {
            if (n.Streak <= 0) return;
            if (n.Streak >= _streak || _streakAge > 1.2f)
            {
                _streak = n.Streak;
                _streakAge = 0;
            }
        }

        public void Tick(float dt)
        {
            var g = G;
            _echo.Set(Num.Live(g.Run.echo));
            _streakAge += dt;
            if (_streakAge > 2.5f) _streak = 0;
            _stoneFlash -= dt;
            for (int i = 0; i < _stoneCells.Length; i++) _stoneCells[i].EnableInClassList("stone__cell--hit", _stoneFlash > 0 && g.StoneActive && i == g.Perm.stones);
            if (_act != g.Perm.act)
            {
                _act = g.Perm.act;
                _fresh = g.InFinale || g.Perm.stones > 0 ? 0 : FreshSeconds;
            }
            // 첫 막에서는 첫 돌이 솟은 뒤에야 셈을 시작한다
            if (_fresh > 0 && g.StoneActive) _fresh -= dt;
            _rule.EnableInClassList("rule--fresh", _fresh > 0 && g.StoneActive && g.StoneProgress < 0.35);

            bool fever = g.Run.feverLeft > 0;
            // 끝을 본 뒤에는 맥을 모으지 않고, 악기만 남아 마음대로 울린다
            _pulse.Show(g.PulseUnlocked || g.Perm.finished);
            _core.Show(!g.Perm.finished);
            if (g.PulseUnlocked && !g.Perm.finished)
            {
                _wave.Set((float)g.Run.pulse, fever ? g.Run.feverLeft / g.FeverSeconds : 0, _host.ViewTime, _spend);
                // 맥놀이가 아직 손에 익지 않았으면 글자를 뒤집어 누를 때임을 알린다
                _pulseFlash -= dt;
                bool call = _pulseFlash > 0 || g.Stats.fevers < 3 && Mathf.Repeat(_host.ViewTime, 1.8f) < 0.9f;
                _core.EnableInClassList("pulse__core--call", call && g.CanRelease && _pulseName.Shown());
            }

            _slow -= dt;
            if (_slow > 0) return;
            _slow = 0.1f;
            Slow(g, fever);
        }

        static void Call(VisualElement tool, bool on) => ((VisualElement)tool.userData).Show(on);

        void Slow(Game g, bool fever)
        {
            // 글자를 키우거나 화면이 좁으면 위의 글이 왼쪽 돌에 닿는다. 그만큼 오른쪽으로 비켜난다
            const float Left = 250;
            float room = resolvedStyle.width - _ui.Shop.resolvedStyle.width, half = Mathf.Max(_stats.resolvedStyle.width, _echo.resolvedStyle.width) * 0.5f;
            if (room > Left) _stats.style.maxWidth = room - Left - 8;
            if (room > 0 && half > 0) _echoBox.style.left = Mathf.Max(0, 2 * (Left + half) - room);
            Spread();
            _rate.Set(g.Run.rate > 0 ? "1초에 " + Num.Live(g.Run.rate) : "");
            int chain = g.Sim.Chain;
            _chain.Set(chain >= 3, chain.ToString("#,##0") + "  " + Num.LiveMult(g.Sim.ChainMult));
            _streakBox.Set(g.Stage >= 2 && g.P.StreakCap > 0, _streak > 0 ? _streak.ToString() : "");
            _wind.Set(g.TailwindLeft > 0, "×2.5  " + Mathf.CeilToInt(g.TailwindLeft) + "초");
            _breath.Set(g.HeavyUnlocked && g.CanTap);
            _breaths.Set(g.Run.breath, g.MaxBreath);
            bool koan = g.Koan != KoanId.None;
            string way = !koan || g.Perm.enlightened[g.Run.koan] ? "" : g.WillEnlighten ? "  " + Boons.Awake : "  " + Num.Percent(Toward(g.Run.echoTotal, g.EnlightenAt));
            _koan.Set(koan, Content.Koans[g.Run.koan].Name + way);

            bool over = g.Perm.finished;
            _season.Set(Words.Season(g));
            _echoBox.Show(!over);
            _stone.Show(!over);
            Day(over && _host.Sky.Dawn > 0.5f);
            bool finale = g.InFinale;
            _stoneTable.Show(!finale && (g.StoneActive || g.Perm.stones > 0));
            _rule.Show(!finale && g.StoneActive);
            _called.Show(finale);
            _finale.Show(finale && !over);
            if (finale)
            {
                _namesCount.Set(g.Perm.bell + " / " + Content.BellCount);
                _names.Set(g.Perm.bell, _ui.Story.Calling);
                bool can = g.CanRingBell;
                _bellSeal.Show(can);
                _bellKey.Show(can);
                _bellFill.style.width = Length.Percent(can ? 0 : (float)Math.Min(100, 100 * g.Run.echo / g.BellCost));
                _bellNext.Set((g.Perm.bell + 1).ToString());
                _bellCost.Set(can ? "종을 친다" : Num.Format(g.BellCost));
                _bellWait.Set(!can && g.Run.rate > 0 ? Num.Wait((g.BellCost - g.Run.echo) / g.Run.rate) : "");
            }
            else
            {
                _ruleA.Set(Words.Rule(g.Act.StoneRule));
                _ruleB.Set(Words.Works);
                for (int i = 0; i < _stoneCells.Length; i++)
                {
                    bool now = i == g.Perm.stones && g.StoneActive;
                    bool done = i < g.Perm.stones;
                    _stoneFills[i].EnableInClassList("stone__fill--done", done);
                    _stonePct[i].Set(now ? Num.Percent(g.StoneProgress, g.StoneProgress < 0.1 ? 1 : 0) : "");
                    _stoneFills[i].style.height = (StoneHigh - 9) * (done ? 1 : now ? (float)g.StoneProgress : 0);
                }
            }

            if (g.PulseUnlocked)
            {
                bool can = g.CanRelease;
                _core.EnableInClassList("pulse__core--can", can);
                _pulseSeal.Show(can);
                _pulseKey.Show(can);
                _pulseName.Show(can || fever);
                _pulseMult.Show(can || fever);
                _pulseMult.Set(fever ? Num.Mult(g.Run.feverMult) : Num.LiveMult(g.FeverMultAt(Math.Max(1, g.Run.pulse))));
            }
            int bands = 0, tools = 1;
            for (int i = 0; i < 4; i++)
            {
                bool on = g.InstrumentUnlocked(i);
                _slots[i].Show(on);
                if (on) bands++;
                _slotSeals[i].Show(!over && g.CanPlay(i));
                _slots[i].EnableInClassList("col--off", !g.CanPlay(i));
            }
            _band.Show(bands > 0);
            _band.Fit(bands);
            _toolScore[1].EnableInClassList("cell--on", _ui.ScoreOn);
            foreach (var (tool, on) in new[] { (_toolBrush, g.BrushUnlocked), (_toolScore, g.ScoreUnlocked), (_toolStill, g.StillUnlocked && !over), (_toolSky, g.StarsUnlocked && !over), (_toolPrint, _ui.CanPrint), (_toolSet, !over), (_toolEnd, over) })
            {
                tool.Show(on);
                if (on) tools++;
            }
            _tools.Fit(tools);
            Call(_toolSky, _ui.AnyStarAffordable());
            Call(_toolStill, g.StillUnlocked && g.AfterglowGain >= Math.Max(8, g.Perm.afterglowTotal * 0.5));
        }

        /// <summary>끝을 본 뒤, 해가 떠 있는 동안에는 흰 종이에 먹으로 적는다.</summary>
        void Day(bool on)
        {
            if (_day == on) return;
            _day = on;
            EnableInClassList("day", on);
            _back.Show(!on);
            foreach (var table in new[] { _tools, _band })
            {
                table.Line = on ? Palette.Ground : Palette.Mark;
                table.Repaint();
            }
            _ui.Toasts.Day(on);
        }

        /// <summary>큰 수가 목표까지 온 길. 자릿수로 재어, 멀었을 때에도 움직임이 보인다.</summary>
        public static float Toward(double now, double goal) =>
            goal <= 0 || now >= goal ? 1 : now <= 10 ? 0 : (float)Math.Max(0, Math.Min(1, Math.Log10(now) / Math.Log10(Math.Max(20, goal))));
    }
}
