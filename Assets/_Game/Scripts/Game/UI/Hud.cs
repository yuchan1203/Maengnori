using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>플레이 중 늘 보이는 것: 울림, 계절과 침묵석, 상생도, 맥, 악기, 도구.</summary>
    public sealed class Hud : VisualElement
    {
        readonly GameUi _ui;
        readonly GameHost _host;
        Game G => _host.Game;

        Label _echo, _rate, _season, _title, _stoneName, _stonePct, _hint, _pulseText, _pulseKey, _bellCost, _bellTitle;
        VisualElement _echoBox, _chips, _dialBox, _stone, _pulse, _core, _instr, _finale, _bell, _bellFill, _tools;
        StoneBar _bar;
        BellTicks _ticks;
        PulseBar _wave;
        WuxingDial _dial;
        readonly Chip _chain = new Chip("연쇄"), _fever = new Chip("맥놀이"), _wind = new Chip("순풍"), _koan = new Chip("화두"), _breath = new Chip("숨");
        readonly VisualElement[] _slots = new VisualElement[4];
        VisualElement _toolBrush, _toolSky, _toolStill, _toolFeat;
        float _heat, _slow, _stoneFlash, _pulseFlash;
        int _streak;
        float _streakAge = 99;

        sealed class Chip : VisualElement
        {
            readonly Label _v;
            public Chip(string name)
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("chip");
                Add(Ui.Text(name));
                Add(_v = Ui.Text("", "chip__v"));
            }

            public void Set(bool on, string v = "", bool hot = false)
            {
                this.Show(on);
                if (!on) return;
                _v.Set(v);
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
            _koan.pickingMode = _chain.pickingMode = _breath.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_chain, Side.Right, t =>
            {
                t.Title("연쇄").Body("최근 3초 동안 운 연꽃의 수. 많이 이어질수록 모든 울림이 커진다.");
                t.Row("지금", G.Sim.Chain + "송이 · " + Num.Mult(G.Sim.ChainMult));
                t.Row("가장 길었던 연쇄", G.Stats.bestChain + "송이");
            });
            _ui.Tip.Attach(_breath, Side.Right, t =>
                t.Title("숨").Body("숨이 차면 길게 눌러 모아 칠 수 있다. 모아 친 물결은 멀리까지 울리고 침묵석에 깊이 박힌다."));
            _ui.Tip.Attach(_koan, Side.Right, KoanTip);
            Add(_echoBox = Ui.Box("echo", Ui.Text("울림", "echo__label"), _echo = Ui.Text("0", "echo__value"), _rate = Ui.Text("", "echo__rate"), _chips));
        }

        void BuildSeason()
        {
            _bar = new StoneBar();
            _bar.AddToClassList("stone__bar");
            _ticks = new BellTicks();
            _stone = Ui.Box("stone",
                Ui.Box("stone__head", _stoneName = Ui.Text("", "stone__name"), _stonePct = Ui.Text("", "stone__pct")),
                _bar, _ticks, _hint = Ui.Text("", "stone__hint"));
            _stone.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_stone, Side.Right, StoneTip);
            _dial = new WuxingDial();
            _dial.AddToClassList("wuxing");
            _dial.pickingMode = PickingMode.Position;
            _ui.Tip.Attach(_dial, Side.Right, DialTip);
            // 달빛이 비친 물 위에서도 글씨가 읽히게 옅은 먹을 깐다
            var wash = new InkWash(Ink.A(Palette.Shade, 0.78f));
            wash.AddToClassList("season__wash");
            var under = new InkWash(Ink.A(Palette.Shade, 0.80f));
            under.AddToClassList("wuxing__wash");
            _dialBox = Ui.Box("wuxing__box", under, _dial);
            Add(Ui.Box("season", wash, _season = Ui.Text("", "season__name"), _title = Ui.Text("", "season__title"), _stone, _dialBox));
        }

        void KoanTip(Tip t)
        {
            var k = Content.Koans[G.Run.koan];
            t.Title("화두 「" + k.Name + "」").Body(k.Line);
            t.Row("얻는 것", k.Gain);
            t.Row("내놓는 것", k.Price);
            if (G.Perm.enlightened[G.Run.koan]) t.Row("깨달음", "이미 얻었다");
            else if (G.WillEnlighten) t.Row("깨달음", "이 밤을 보내면 남는다");
            else t.Row("깨달음까지 남은 울림", Num.Format(G.EnlightenAt - G.Run.echoTotal));
        }

        void StoneTip(Tip t)
        {
            if (G.InFinale)
            {
                t.Title("제야의 종").Body("서른세 번을 모두 울리면 밤이 끝난다. 한 번 칠 때마다 모든 울림이 커진다.");
                t.Row("한 번 칠 때마다", "모든 울림 " + Num.Mult(Game.BellMult));
                if (G.Perm.bell < Content.BellCount) t.Row("다음 종이 남기는 여운", Num.Format(G.BellAfterglow(G.Perm.bell + 1)));
                return;
            }
            t.Title("침묵석").Body(G.Act.StoneHint);
            if (!G.StoneActive) return;
            t.Row("남은 힘", Num.Format(G.Perm.stoneHp) + " / " + Num.Format(G.StoneMaxHp));
            if (G.StonePowerRate > 0) t.Row("이대로면", Num.Wait(G.Perm.stoneHp / G.StonePowerRate));
            t.Row("깨면", "모든 울림이 영구히 " + Num.Mult(G.Act.StoneMult));
            t.Row("지금까지 푼 소리", Num.Mult(G.StoneMult));
        }

        void DialTip(Tip t)
        {
            t.Title("오행 상생").Body("토는 금을, 금은 수를, 수는 목을, 목은 화를, 화는 다시 토를 낳는다. 낳는 차례로 울리면 단이 쌓이고, 단마다 울림이 커진다.");
            t.Row("단마다", "×" + G.P.StreakBase.ToString("0.00"));
            t.Row("쌓이는 한도", G.P.StreakCap + "단");
            t.Row("가장 길게 이은 상생", G.Stats.bestStreak + "단");
            if (G.P.LoopBonus > 1) t.Row("한 바퀴 돌 때마다", "×" + G.P.LoopBonus.ToString("0.0"));
        }

        void BuildPulse()
        {
            _wave = new PulseBar();
            _wave.AddToClassList("pulse__bar");
            _core = Ui.Box("pulse__core", Ui.Box("pulse__line", _pulseKey = Ui.Text("스페이스", "pulse__key"), _pulseText = Ui.Text("", "pulse__text")), _wave);
            _core.Press(() => { if (!G.ReleasePulse()) UiSound.Deny(); });
            _ui.Tip.Attach(_core, Side.Above, t =>
            {
                t.Title("맥").Body("겹물결이 맥을 채운다. 한 칸이 차면 언제든 터뜨릴 수 있고, 세 칸까지 모을수록 더 크게 운다.");
                t.Row(G.CanRelease ? "지금 터뜨리면" : "한 칸에 터뜨리면", Num.Mult(G.FeverMultAt(Math.Max(1, G.Run.pulse))));
                t.Row("세 칸을 모으면", Num.Mult(G.FeverMultAt(3)));
                t.Row("이어지는 시간", G.FeverSeconds.ToString("0") + "초");
            });
            _instr = Ui.Box("instr");
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var def = Content.Instruments[i];
                var disc = Ui.Box("instr__disc", Ui.Text(def.Hanja.Substring(def.Hanja.Length - 1), "instr__hanja"));
                _slots[i] = Ui.Box("instr__slot", disc, Ui.Text(def.Name, "tool__name"), Ui.Text((i + 1).ToString(), "tool__key"));
                _slots[i].Press(() => Play(k), () => G.CanPlay(k));
                _instr.Add(_slots[i]);
                _ui.Tip.Attach(_slots[i], Side.Above, t =>
                {
                    t.Title(def.Name).Body(def.Active);
                    t.Row("드는 맥", Num.Percent(def.PulseCost));
                    t.Row("늘 하는 일", def.Passive);
                });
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

        VisualElement Tool(GlyphKind kind, string name, string key, Action act, Side side, string title, string body)
        {
            var t = Ui.Box("tool", Ui.Box("tool__disc", new Glyph(kind)), Ui.Text(name, "tool__name"), Ui.Text(key, "tool__key"));
            t.Press(act);
            _ui.Tip.Attach(t, side, x => x.Title(title).Body(body));
            _tools.Add(t);
            return t;
        }

        void BuildTools()
        {
            _tools = Ui.Box("tools");
            _toolBrush = Tool(GlyphKind.Brush, "붓", "B", () => _ui.Input.ToggleBrush(), Side.Above, "붓길", "호수에 길을 그으면 연꽃이 그 길을 따라 핀다. 언제든 공짜로 다시 그을 수 있다.");
            _toolStill = Tool(GlyphKind.Still, "고요", "Q", () => _ui.Toggle(_ui.Still), Side.Above, "고요", "오늘 밤을 잠재우고 여운을 남긴다. 연꽃과 기예, 악기는 물에 풀리고, 여운과 별자리, 깨진 침묵석은 남는다.");
            _toolSky = Tool(GlyphKind.Sky, "천문도", "S", () => _ui.Toggle(_ui.Sky), Side.Above, "천문도", "여운으로 별자리를 켠다. 켜진 별은 밤이 바뀌어도 꺼지지 않는다.");
            _toolFeat = Tool(GlyphKind.Feat, "업적", "A", () => _ui.Toggle(_ui.Feats), Side.Above, "업적", "하나 이룰 때마다 모든 울림이 5%씩 커진다.");
            Tool(GlyphKind.Gear, "설정", "Esc", () => _ui.Toggle(_ui.Settings), Side.Above, "설정", "소리와 화면, 저장.");
            Add(_tools);
        }

        void BuildFinale()
        {
            _bellFill = Ui.Box("item__fill");
            _bell = Ui.Box("bellbtn", _bellFill, _bellTitle = Ui.Text("범종을 친다", "bellbtn__a"), _bellCost = Ui.Text("", "bellbtn__b"));
            _bell.Press(() => G.RingBell(), () => G.CanRingBell);
            Add(_finale = Ui.Box("finale", _bell));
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
            _echo.Set(Num.Format(g.Run.echo));
            _heat = Mathf.Max(0, _heat - dt * 0.8f);
            _streakAge += dt;
            if (_streakAge > 2.5f) _streak = 0;
            _stoneFlash -= dt;
            _stone.EnableInClassList("stone--flash", _stoneFlash > 0);

            bool fever = g.Run.feverLeft > 0;
            _pulse.Show(g.PulseUnlocked);
            if (g.PulseUnlocked)
            {
                _wave.Set((float)g.Run.pulse, fever ? g.Run.feverLeft / g.FeverSeconds : 0, _host.ViewTime);
                _core.EnableInClassList("pulse__core--ready", g.CanRelease);
                _core.EnableInClassList("pulse__core--fever", fever);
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
            // 글자를 키우거나 화면이 좁으면 칩이 왼쪽 침묵석 칸에 닿는다. 그만큼 오른쪽으로 비켜난다
            float room = resolvedStyle.width - 408, half = _chips.resolvedStyle.width * 0.5f;
            if (room > 0 && half > 0) _echoBox.style.left = Mathf.Max(0, 2 * (376 + half) - room);
            _rate.Set("초당 " + Num.Format(g.Run.rate));
            int chain = g.Sim.Chain;
            _chain.Set(chain >= 3, chain + "송이  " + Num.Mult(g.Sim.ChainMult), chain >= 100);
            _fever.Set(fever, Num.Mult(g.Run.feverMult) + "  " + Mathf.CeilToInt(g.Run.feverLeft) + "초", true);
            _wind.Set(g.TailwindLeft > 0, "×2.5  " + Mathf.CeilToInt(g.TailwindLeft) + "초", true);
            _breath.Set(g.HeavyUnlocked && g.CanTap, g.MaxBreath > 1 ? Mathf.FloorToInt(g.Run.breath) + " / " + g.MaxBreath : g.Run.breath >= 1 ? "가득" : Num.Percent(g.Run.breath), g.Run.breath >= 1);
            _koan.Set(g.Koan != KoanId.None, Content.Koans[g.Run.koan].Name, g.WillEnlighten);

            _season.Set(g.Act.Season);
            _title.Set(g.Act.Title + " · " + Ui.Ordinal(g.Perm.nights + 1) + " 밤");
            bool finale = g.InFinale;
            _bar.Show(!finale);
            _ticks.Show(finale);
            _finale.Show(finale && !g.Perm.finished);
            if (finale)
            {
                _stoneName.Set("제야의 종");
                _stonePct.Set(g.Perm.bell + " / 33");
                _ticks.Set(g.Perm.bell);
                _hint.Set("한 번에 한 사람씩 보낸다.");
                bool can = g.CanRingBell;
                _bell.EnableInClassList("bellbtn--can", can);
                _bellFill.style.width = Length.Percent((float)Math.Min(100, 100 * g.Run.echo / g.BellCost));
                _bellTitle.Set(Ui.Ordinal(g.Perm.bell + 1) + " 종을 친다");
                _bellCost.Set(can ? "Enter" : Num.Format(g.BellCost) + " 울림" + (g.Run.rate > 0 ? " · " + Num.Wait((g.BellCost - g.Run.echo) / g.Run.rate) : ""));
            }
            else
            {
                _stoneName.Set(Ui.Ordinal(Math.Min(4, g.Perm.stones + 1)) + " 침묵석");
                _stonePct.Set(g.StoneActive ? Num.Percent(g.StoneProgress, g.StoneProgress < 0.1 ? 1 : 0) : "");
                _hint.Set(g.Act.StoneHint);
            }

            if (g.PulseUnlocked)
            {
                _pulseKey.Show(g.CanRelease);
                _pulseText.Set(fever ? "맥놀이가 일어났다"
                    : g.CanRelease ? "맥놀이 " + Num.Mult(g.FeverMultAt(g.Run.pulse)) + (g.Run.pulse >= 3 ? " · 가득 찼다" : "")
                    : "맥 " + Num.Percent(g.Run.pulse));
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

        /// <summary>제야의 종 서른셋.</summary>
        sealed class BellTicks : VisualElement
        {
            int _n = -1;
            public BellTicks()
            {
                pickingMode = PickingMode.Ignore;
                style.height = 58;
                style.marginTop = 8;
                generateVisualContent += Draw;
            }

            public void Set(int n)
            {
                if (n == _n) return;
                _n = n;
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                float w = contentRect.width;
                for (int i = 0; i < 33; i++)
                {
                    int row = i / 11, col = i % 11;
                    var at = new Vector2(10 + col * (w - 20) / 10f, 9 + row * 20);
                    bool on = i < _n;
                    p.fillColor = on ? Palette.Gold : Ink.A(Palette.Paper, 0.14f);
                    p.BeginPath();
                    p.Arc(at, on ? 6 : 4.5f, 0, 360);
                    p.Fill();
                }
            }
        }
    }
}
