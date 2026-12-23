using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>놀이하는 동안 늘 보이는 것: 울림, 계절과 침묵석, 상생도, 맥, 악기, 도구.</summary>
    public sealed class Hud : VisualElement
    {
        /// <summary>계절이 바뀌면 그 계절의 돌을 깨는 법이 한동안 크게 보인다.</summary>
        const float FreshSeconds = 16;

        readonly GameUi _ui;
        readonly GameHost _host;
        Game G => _host.Game;

        Label _echo, _rate, _season, _stonePct, _pulseText;
        VisualElement _echoBox, _chips, _dialBox, _stone, _pulse, _core, _instr, _finale, _bell, _bellFill, _tools, _ready;
        Picto _rule;
        StoneBar _bar;
        KeepsakeGrid _names;
        PulseBar _wave;
        WuxingDial _dial;
        Worth _bellNext, _bellCost;
        Label _bellWait;
        VisualElement _bellKey;
        readonly Chip _chain = new Chip(Sign.Ensemble), _fever = new Chip(Sign.Pulse), _wind = new Chip(Sign.Wind), _koan = new Chip(Sign.Awake), _breath = new Chip(Sign.Hold);
        readonly VisualElement[] _slots = new VisualElement[4];
        VisualElement _toolBrush, _toolSky, _toolStill;
        float _heat, _slow, _stoneFlash, _pulseFlash, _fresh, _spend;
        int _streak, _act = -1;
        float _streakAge = 99;

        /// <summary>시범 손이 짚을 것들.</summary>
        public VisualElement ToolBrush => _toolBrush;
        public VisualElement ToolStill => _toolStill;
        public VisualElement ToolSky => _toolSky;
        public VisualElement PulseCore => _core;
        public VisualElement BellButton => _bell;

        /// <summary>지금 걸려 있는 효과 하나. 남은 때는 그림 둘레의 고리로 보인다.</summary>
        sealed class Chip : VisualElement
        {
            readonly Label _v;
            readonly RingGauge _ring = new RingGauge(2.4f);
            readonly SignIcon _icon;

            public Chip(Sign sign)
            {
                pickingMode = PickingMode.Position;
                AddToClassList("chip");
                Add(Ui.Box("chip__pic", _ring, _icon = new SignIcon(sign, 20)));
                Add(_v = Ui.Text("", "chip__v"));
            }

            public Sign Sign { set => _icon.Sign = value; }

            public void Set(bool on, string v = "", bool hot = false, float ring = -1)
            {
                this.Show(on);
                if (!on) return;
                _v.Set(v);
                _v.Show(v != "");
                _icon.Tint = hot ? Palette.Gold : Palette.Paper;
                _ring.Set(ring, hot ? Palette.Gold : Palette.Paper);
                EnableInClassList("chip--hot", hot);
            }
        }

        public Hud(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill hud");
            BuildEcho();
            BuildSeason();
            BuildPulse();
            BuildTools();
            BuildFinale();
        }

        void BuildEcho()
        {
            _chips = Ui.Box("chips", _chain, _fever, _wind, _breath, _koan);
            _ui.Tip.Attach(_chain, Side.Below, t => t.Play(Scene.Ensemble).Change(Sign.Echo, "", Num.LiveMult(G.Sim.ChainMult))
                .Row(Sign.Ensemble, G.Sim.Chain.ToString(), Palette.Gold).Row(Sign.Feat, Num.Format(G.Stats.bestChain)));
            _ui.Tip.Attach(_fever, Side.Below, t => t.Play(Scene.Fever));
            _ui.Tip.Attach(_wind, Side.Below, t => t.Play(Scene.Guest));
            _ui.Tip.Attach(_breath, Side.Below, t => t.Play(Scene.Heavy));
            _ui.Tip.Attach(_koan, Side.Below, KoanTip);
            Add(_echoBox = Ui.Box("echo", Ui.Box("echo__line", new SignIcon(Sign.Echo, 46).Of(Palette.Gold), _echo = Ui.Text("0", "echo__value")), _rate = Ui.Text("", "echo__rate"), _chips));
        }

        void BuildSeason()
        {
            _bar = new StoneBar();
            _bar.AddToClassList("stone__bar");
            _names = new KeepsakeGrid();
            _rule = new Picto();
            _rule.AddToClassList("stone__rule");
            _stone = Ui.Box("stone", _rule, _names, Ui.Box("stone__line", _bar, _stonePct = Ui.Text("", "stone__pct")));
            _stone.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_stone, Side.Right, StoneTip);
            _dial = new WuxingDial();
            _dial.AddToClassList("wuxing");
            _dial.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_dial, Side.Right, DialTip);
            // 달빛이 비친 물 위에서도 읽히게 옅은 먹을 깐다
            var wash = new InkWash(Ink.A(Palette.Shade, 0.78f));
            wash.AddToClassList("season__wash");
            var under = new InkWash(Ink.A(Palette.Shade, 0.80f));
            under.AddToClassList("wuxing__wash");
            _dialBox = Ui.Box("wuxing__box", under, _dial);
            Add(Ui.Box("season", wash, _season = Ui.Text("", "season__name"), _stone, _dialBox));
        }

        void KoanTip(Tip t)
        {
            var k = Content.Koans[G.Run.koan];
            t.Name(k.Name);
            t.Row(Boons.Of(k.Gain), k.GainBy, Palette.Gold);
            t.Row(Boons.Of(k.Loss), k.LossBy, Palette.Vermilion, k.LossBy == "");
            if (!G.Perm.enlightened[G.Run.koan]) t.Row(Sign.Awake, Num.Format(G.Run.echoTotal) + " / " + Num.Format(G.EnlightenAt));
        }

        void StoneTip(Tip t)
        {
            if (G.InFinale)
            {
                t.Change(Sign.Echo, "", Num.Mult(Game.BellMult));
                if (G.Perm.bell < Content.BellCount) t.Row(Sign.Glow, "+" + Num.Format(G.BellAfterglow(G.Perm.bell + 1)), Palette.Tones[5]);
                return;
            }
            t.Play(Scenes.Rule(G.Act.StoneRule)).Change(Sign.Echo, "", Num.Mult(G.Act.StoneMult));
            if (!G.StoneActive) return;
            t.Row(Sign.Stone, Num.Format(G.Perm.stoneHp));
            string wait = G.StonePowerRate > 0 ? Num.Wait(G.Perm.stoneHp / G.StonePowerRate) : "";
            if (wait != "") t.Row(Sign.Time, wait);
        }

        void DialTip(Tip t)
        {
            t.Play(G.LoopClosed ? Scene.Loop : Scene.Harmony);
            t.Row(Sign.Harmony, Num.Mult(G.P.StreakBase), Palette.Gold);
            t.Row(Sign.Loop, "≤ " + G.P.StreakCap);
            t.Row(Sign.Feat, G.Stats.bestStreak.ToString());
            if (G.P.LoopBonus > 1) t.Row(Sign.Again, Num.Mult(G.P.LoopBonus), Palette.Gold);
        }

        void BuildPulse()
        {
            _wave = new PulseBar();
            _wave.AddToClassList("pulse__bar");
            _ready = Ui.Box("pulse__line", new KeyShape(false), _pulseText = Ui.Text("", "pulse__text"));
            _core = Ui.Box("pulse__core", _ready, _wave);
            _core.Press(() => { if (!G.ReleasePulse()) UiSound.Deny(); });
            _ui.Tip.Attach(_core, Side.Above, t =>
            {
                t.Name("맥놀이").Play(G.Stats.fevers > 0 ? Scene.Fever : Scene.Overlap);
                for (int i = 1; i <= 3; i++) t.Row(Sign.Third1 + i - 1, Num.Mult(G.FeverMultAt(i)), G.Run.pulse >= i ? Palette.Gold : Palette.Paper);
                t.Row(Sign.Time, Num.Seconds(G.FeverSeconds));
            });
            _instr = Ui.Box("instr");
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                _slots[i] = Ui.Box("instr__slot", Ui.Box("instr__disc", new SignIcon(Signs.Of((InstrumentId)i), 34)), Ui.Text((i + 1).ToString(), "tool__key"));
                _slots[i].Press(() => Play(k), () => G.CanPlay(k));
                _instr.Add(_slots[i]);
                _ui.Tip.Attach(_slots[i], Side.Above, t => ShopPanel.BandTip(t.Row(Sign.Pulse, "-" + Num.Percent(Content.Instruments[k].PulseCost), Palette.Vermilion), G, k));
                _slots[i].RegisterCallback<PointerEnterEvent>(_ => _spend = (float)Content.Instruments[k].PulseCost);
                _slots[i].RegisterCallback<PointerLeaveEvent>(_ => _spend = 0);
            }
            var under = new InkWash(Ink.A(Palette.Shade, 0.80f));
            under.AddToClassList("pulse__wash");
            _pulse = Ui.Box("pulse", Ui.Box("pulse__inner", under, _core, _instr));
            Add(_pulse);
        }

        public void Play(int i)
        {
            if (!G.InstrumentUnlocked(i)) return;
            if (!G.PlayInstrument(i)) UiSound.Deny();
        }

        VisualElement Tool(Sign sign, string name, string key, Action act, Action<Tip> more = null)
        {
            var t = Ui.Box("tool", Ui.Box("tool__disc", new SignIcon(sign, 32)), Ui.Text(key, "tool__key"));
            t.Press(act);
            _ui.Tip.Attach(t, Side.Above, x => { x.Name(name); more?.Invoke(x); });
            _tools.Add(t);
            return t;
        }

        void BuildTools()
        {
            _tools = Ui.Box("tools");
            _toolBrush = Tool(Sign.Brush, "붓", "B", () => _ui.Input.ToggleBrush(), t => t.Play(Scene.Path));
            _toolStill = Tool(Sign.Still, "고요", "Q", () => _ui.Toggle(_ui.Still), t => t.Play(Scene.Rest).Row(Sign.Glow, "+" + Num.Format(G.AfterglowGain), Palette.Tones[5]));
            _toolSky = Tool(Sign.Sky, "천문도", "S", () => _ui.Toggle(_ui.Sky), t => t.Play(Scene.Kindle).Row(Sign.Glow, Num.Format(G.Perm.afterglow), Palette.Tones[5]).Row(Sign.Star, Content.LitStars(G) + " / " + Content.Stars.Length));
            Tool(Sign.Feat, "업적", "A", () => _ui.Toggle(_ui.Feats), t => t.Row(Sign.Echo, Num.Mult(G.AchievementMult), Palette.Gold));
            Tool(Sign.Gear, "설정", "Esc", () => _ui.Toggle(_ui.Settings));
            Add(_tools);
        }

        void BuildFinale()
        {
            _bellFill = Ui.Box("item__fill");
            _bell = Ui.Box("bellbtn", _bellFill, _bellNext = new Worth(Sign.NewYear, "bellbtn__a", 40),
                Ui.Box("bellbtn__b", _bellCost = new Worth(Sign.Echo, "item__cost", 18), _bellWait = Ui.Text("", "item__times"), _bellKey = new KeyShape(true)));
            _bell.Press(() => G.RingBell(), () => G.CanRingBell);
            Add(_finale = Ui.Box("finale", _bell));
        }

        /// <summary>저장을 새로 열었다. 앞 판에서 울리던 것과 이어 온 수를 지운다.</summary>
        public void Forget()
        {
            _act = -1;
            _streak = 0;
            _streakAge = 99;
            _heat = _slow = _stoneFlash = _pulseFlash = _fresh = _spend = 0;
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
            _heat = Mathf.Min(1, _heat + 0.05f + n.Streak * 0.01f);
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
            _heat = Mathf.Max(0, _heat - dt * 0.8f);
            _streakAge += dt;
            if (_streakAge > 2.5f) _streak = 0;
            _stoneFlash -= dt;
            _stone.EnableInClassList("stone--flash", _stoneFlash > 0);
            if (_act != g.Perm.act)
            {
                _act = g.Perm.act;
                _fresh = g.InFinale || g.Perm.stones > 0 ? 0 : FreshSeconds;
            }
            // 첫 막에서는 첫 돌이 솟은 뒤에야 셈을 시작한다
            if (_fresh > 0 && g.StoneActive) _fresh -= dt;
            _stone.EnableInClassList("stone--fresh", _fresh > 0 && g.StoneActive && g.StoneProgress < 0.35);

            bool fever = g.Run.feverLeft > 0;
            _pulse.Show(g.PulseUnlocked);
            if (g.PulseUnlocked)
            {
                _wave.Set((float)g.Run.pulse, fever ? g.Run.feverLeft / g.FeverSeconds : 0, _host.ViewTime, _spend);
                _core.EnableInClassList("pulse__core--ready", g.CanRelease);
                // 맥놀이가 아직 손에 익지 않았으면 숨 쉬듯 밝아져 누를 때임을 알린다
                _pulseFlash -= dt;
                bool call = g.CanRelease && g.Stats.fevers < 3 && Mathf.Repeat(_host.ViewTime, 1.8f) < 0.9f;
                _core.EnableInClassList("pulse__core--call", _pulseFlash > 0 || call);
            }
            _dialBox.Show(g.Stage >= 2);
            if (g.Stage >= 2) _dial.Set(g, _host.ViewTime, _heat, _streak);
            if (g.StoneActive) _bar.Set(g.Perm.stones, (float)g.StoneProgress);

            _slow -= dt;
            if (_slow > 0) return;
            _slow = 0.1f;
            Slow(g, fever);
        }

        void Slow(Game g, bool fever)
        {
            // 글자를 키우거나 화면이 좁으면 칩이 왼쪽 침묵석 칸에 닿는다. 그만큼 오른쪽으로 비켜나고, 상점까지 닿으면 줄을 바꾼다
            const float Left = 344;
            float room = resolvedStyle.width - _ui.Shop.resolvedStyle.width, half = _chips.resolvedStyle.width * 0.5f;
            if (room > Left) _chips.style.maxWidth = room - Left - 8;
            if (room > 0 && half > 0) _echoBox.style.left = Mathf.Max(0, 2 * (Left + half) - room);
            _rate.Set("+" + Num.Live(g.Run.rate) + "/초");
            int chain = g.Sim.Chain;
            _chain.Set(chain >= 3, chain + "  " + Num.LiveMult(g.Sim.ChainMult), chain >= 100);
            _fever.Set(fever, Num.Mult(g.Run.feverMult), true, g.Run.feverLeft / g.FeverSeconds);
            _wind.Set(g.TailwindLeft > 0, "×2.5", true, g.TailwindLeft / Game.TailwindSeconds);
            bool full = g.Run.breath >= g.MaxBreath;
            _breath.Set(g.HeavyUnlocked && g.CanTap, g.MaxBreath > 1 ? Mathf.FloorToInt(g.Run.breath) + " / " + g.MaxBreath : "", g.Run.breath >= 1, full ? 1 : g.Run.breath - Mathf.Floor(g.Run.breath));
            bool koan = g.Koan != KoanId.None;
            _koan.Set(koan, Content.Koans[g.Run.koan].Name, g.WillEnlighten, koan && !g.Perm.enlightened[g.Run.koan] ? Toward(g.Run.echoTotal, g.EnlightenAt) : 1);
            if (koan) _koan.Sign = Boons.Of(Content.Koans[g.Run.koan].Gain);

            _season.Set(g.Act.Season);
            bool finale = g.InFinale;
            _rule.Show(!finale);
            _bar.Show(!finale);
            _names.Show(finale);
            _finale.Show(finale && !g.Perm.finished);
            if (finale)
            {
                _stonePct.Set(g.Perm.bell + " / " + Content.BellCount);
                _names.Set(g.Perm.bell);
                bool can = g.CanRingBell;
                _bell.EnableInClassList("bellbtn--can", can);
                _bellFill.style.width = Length.Percent((float)Math.Min(100, 100 * g.Run.echo / g.BellCost));
                _bellNext.Of(can ? Palette.Gold : Palette.Paper).Set((g.Perm.bell + 1).ToString());
                _bellCost.Show(!can);
                _bellCost.Of(Ink.A(Palette.Paper, 0.6f)).Set(Num.Format(g.BellCost));
                _bellWait.Set(!can && g.Run.rate > 0 ? Num.Wait((g.BellCost - g.Run.echo) / g.Run.rate) : "");
                _bellKey.Show(can);
            }
            else
            {
                _rule.Set(Scenes.Rule(g.Act.StoneRule));
                _stonePct.Set(g.StoneActive ? Num.Percent(g.StoneProgress, g.StoneProgress < 0.1 ? 1 : 0) : "");
            }

            if (g.PulseUnlocked)
            {
                _ready.style.visibility = g.CanRelease ? Visibility.Visible : Visibility.Hidden;
                _pulseText.Set(Num.LiveMult(g.FeverMultAt(Math.Max(1, g.Run.pulse))));
            }
            for (int i = 0; i < 4; i++)
            {
                _slots[i].Show(g.InstrumentUnlocked(i));
                _slots[i].EnableInClassList("instr__slot--ready", g.CanPlay(i));
            }
            _toolBrush.Show(g.BrushUnlocked);
            _toolStill.Show(g.StillUnlocked);
            _toolSky.Show(g.StarsUnlocked);
            _toolSky.EnableInClassList("tool--call", _ui.AnyStarAffordable());
            _toolStill.EnableInClassList("tool--call", g.StillUnlocked && g.AfterglowGain >= Math.Max(8, g.Perm.afterglowTotal * 0.5));
        }

        /// <summary>큰 수가 목표까지 온 길. 자릿수로 재어, 멀었을 때에도 움직임이 보인다.</summary>
        public static float Toward(double now, double goal) =>
            goal <= 0 || now >= goal ? 1 : now <= 10 ? 0 : (float)Math.Max(0, Math.Min(1, Math.Log10(now) / Math.Log10(Math.Max(20, goal))));
    }
}
