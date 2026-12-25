using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>이야기의 그림과 말, 그리고 장막. 시간은 StoryDirector가 잰다.</summary>
    public sealed class StoryOverlay : VisualElement
    {
        const float HomeSeconds = 0.9f, FadeSeconds = 1.1f;

        readonly GameUi _ui;
        readonly VisualElement _veil, _verse, _lines, _night, _book;
        readonly Jeonggan _skip = KeyCell.Table(75, 1);
        readonly Stele _stele;
        readonly Slip _slip;
        readonly BrushName _season, _nightName = new BrushName(73, "", 112);
        readonly Label _nightGain, _nightKoan;
        float _veilNow, _veilTo, _veilSpeed = 1, _seasonIn, _home, _homeStay, _panel;
        bool _homing, _fading, _day;

        /// <summary>제야의 종이 지금 부르고 있는 사람. 없으면 -1이다.</summary>
        public int Calling => _slip.Who;

        public StoryOverlay(GameUi ui)
        {
            _ui = ui;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill story");
            Add(_stele = new Stele(ui.Host.Art.rubbing));
            Add(_slip = new Slip());
            Add(_verse = Ui.Box("verse", (_lines = Ui.Box("verse__in")).Rubbed(Rub.Small, 71)));
            Add(_veil = Ui.Box("fill veil"));
            Add(_season = new BrushName(23));
            _season.AddToClassList("story__season");
            Add(_night = Ui.Box("night", _nightName, Ui.Box("night__left", _nightGain = Ui.Text(""), _nightKoan = Ui.Text("")).Rubbed(Rub.Small, 74)));
            Add(_book = Ui.Box("book", new BrushName(101, Words.Title, 230), new Down("book__sub", 34, Words.Subtitle).Rubbed(Rub.Small, 102)));
            KeyCell.Put(_skip, "", "넘기기", out var seal);
            seal.Show(true);
            _skip.AddToClassList("skip");
            Add(_skip);
            _skip.style.opacity = _night.style.opacity = _book.style.opacity = _verse.style.opacity = 0;
            _season.Show(false);
        }

        /// <summary>상점이 열려 있으면 그만큼 비켜 호수 가운데에 글을 놓는다.</summary>
        public void Beside(float panel) => _panel = panel;

        /// <summary>해가 뜨면 글씨를 종이 위의 먹빛으로 바꾼다.</summary>
        public void Day(bool on)
        {
            _day = on;
            _skip.Line = on ? Palette.Ground : Palette.Mark;
            _skip.Repaint();
            EnableInClassList("day", on);
        }

        // ─── 비석 ─────────────────────────────────────────────────────

        /// <summary>비석에 종이를 대고 이번 돌의 그림과 글을 두드려 낸다.</summary>
        public void Paint(int act, int layer)
        {
            _stele.Open(act, layer, _ui.Host.Game.Data.settings.reduceMotion);
            UiSound.Play?.Invoke("scroll");
        }

        public bool Painted => _stele.Done;
        public void FinishPaint() => _stele.Finish();

        /// <summary>종이를 걷는다.</summary>
        public void Peel()
        {
            if (_stele.Shown) UiSound.Play?.Invoke("roll");
            _stele.Close();
        }

        // ─── 하늘에 내려 쓰는 말 ──────────────────────────────────────

        /// <summary>오른쪽 하늘에 한 줄을 더 내려 쓴다. 앞서 쓴 줄의 왼쪽에 선다.</summary>
        public void Line(string text)
        {
            if (_fading) Wipe();
            VisualElement d = _day ? new BrushName(-1, text, 84) : new Down("verse__line--night", 46, text);
            d.AddToClassList("verse__line");
            d.style.opacity = 0;
            _lines.Add(d);
            d.schedule.Execute(() => d.style.opacity = 1).StartingIn(20);
            _verse.style.opacity = 1;
        }

        /// <summary>쓴 줄을 함께 지운다.</summary>
        public void HideLines()
        {
            _verse.style.opacity = 0;
            _fading = true;
            _verse.schedule.Execute(() => { if (_fading) Wipe(); }).StartingIn((long)(FadeSeconds * 1000));
        }

        void Wipe()
        {
            _fading = false;
            _lines.Clear();
        }

        /// <summary>제야의 종이 부르는 한 사람을 흰 종이에 적어 세운다.</summary>
        public void Call(int who) => _slip.Call(who, _ui.Host.Game.BellLine(who), _ui.Host.Game.Data.settings.reduceMotion);

        // ─── 크게 거는 이름 ───────────────────────────────────────────

        /// <summary>새 계절의 이름을 크게 건다. 장막이 덮여 있으면 먹 위에 바로 선다.</summary>
        public void Season(string name)
        {
            _season.Set(name);
            _season.Show(true);
            // 자리는 다음 프레임에 잡힌다. 그 전에 지난번에 물러난 자리에서 번쩍이지 않게 한다
            _season.style.opacity = 0;
            _seasonIn = _veilNow > 0.9f ? 1 : 0;
            _homing = false;
            _home = 0;
        }

        /// <summary>걸었던 계절의 이름이 왼쪽 위 제자리로 줄어들며 내려앉는다.</summary>
        public void SeasonHome()
        {
            _homing = true;
            _homeStay = 0;
        }

        /// <summary>새 밤의 차례와, 지난밤이 남긴 여운과 고른 화두.</summary>
        public void Night(int n, double gain, int koan)
        {
            _nightName.Set(Words.Night(n));
            _nightGain.Show(gain >= 1);
            _nightGain.Set(Words.Afterglow + " +" + Num.Format(gain));
            _nightKoan.Show(koan > 0);
            _nightKoan.Set("화두 " + Content.Koans[koan].Name);
            _night.style.opacity = 1;
        }

        /// <summary>끝에 거는 놀이의 이름.</summary>
        public void BigLogo() => _book.style.opacity = 1;

        public void HideBig() => _night.style.opacity = _book.style.opacity = 0;

        void Place(float dt)
        {
            if (!_season.Shown()) return;
            float w = contentRect.width, h = contentRect.height, sw = _season.layout.width, sh = _season.layout.height;
            if (!(w > 1) || !(sw > 1)) return;
            bool still = _ui.Host.Game.Data.settings.reduceMotion;
            _seasonIn = Mathf.MoveTowards(_seasonIn, 1, dt / 0.8f);
            if (_homing) _home = Mathf.MoveTowards(_home, 1, dt / HomeSeconds);
            float k = _home * _home * (3 - 2 * _home), size = still ? 2 : Mathf.Lerp(2, 1, k);
            var big = new Vector2(w * 0.5f - sw, h * 0.33f - sh);
            var home = this.WorldToLocal(_ui.Hud.SeasonName.worldBound.position);
            var at = still ? big : Vector2.Lerp(big, home, k);
            _season.style.translate = new Translate(at.x, at.y);
            _season.style.scale = new Scale(Vector2.one * size);
            _season.style.opacity = still ? _seasonIn * (1 - k) : _seasonIn;
            if (_home < 1) return;
            // 제자리의 이름이 다 떠오른 뒤에 물러난다. 겹쳐 있는 동안에는 하나로 보인다
            if (_ui.Hud.resolvedStyle.opacity > 0.98f && _ui.Hud.visible || (_homeStay += dt) > 3) _season.Show(false);
        }

        // ─── 장막과 넘기기 ────────────────────────────────────────────

        public void Veil(float to, float seconds)
        {
            _veilTo = to;
            _veilSpeed = Mathf.Abs(to - _veilNow) / Mathf.Max(0.01f, seconds);
        }

        public void Skippable(bool on) => _skip.style.opacity = on ? 1 : 0;

        public void Clear_()
        {
            HideLines();
            HideBig();
            _season.Show(false);
            _slip.Drop();
            Peel();
            Skippable(false);
            Day(false);
            Veil(0, 0.6f);
        }

        public void Tick(float dt)
        {
            _veilNow = Mathf.MoveTowards(_veilNow, _veilTo, _veilSpeed * dt);
            _veil.style.opacity = _veilNow;
            _stele.Tick(dt);
            Place(dt);
            // 놀이 중에는 종 표의 오른쪽에, 끝맺음에서는 화면 가운데에 선다
            _slip.EnableInClassList("slip--alone", _panel <= 0);
            _slip.style.left = (contentRect.width - _panel) * 0.5f + (_panel > 0 ? 215 : -46);
            _slip.Tick(dt);
        }
    }

    /// <summary>
    /// 첫 화면. 옛 책의 겉장처럼 왼쪽 위에 이름을 적은 종이 한 장(제첨)을 붙이고, 놀이 화면의 도구가 놓이는 자리에 이어 할 데와 설정, 끝내기를 둔다.
    /// 끝까지 본 뒤에는 결말의 책장처럼 흰 종이가 된다.
    /// </summary>
    public sealed class TitleScreen : VisualElement
    {
        readonly GameUi _ui;
        readonly GhostHand _hand;
        VisualElement _slip;
        Jeonggan _menu;
        bool _new;

        public TitleScreen(GameUi ui)
        {
            _ui = ui;
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill title");
            Add(_hand = new GhostHand());
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        /// <summary>글자를 키워 화면이 낮아지면, 이름 종이를 아래의 표에 닿지 않을 만큼 줄인다.</summary>
        void Fit()
        {
            if (_slip == null || !(_slip.layout.height > 0)) return;
            float room = _menu.layout.yMin - 26 - _slip.layout.yMin, k = Mathf.Min(1, room / _slip.layout.height);
            _slip.style.scale = new Scale(new Vector2(k, k));
        }

        public void Refresh(GameHost host)
        {
            var g = host.Game;
            bool done = g.Perm.finished;
            _new = !host.HadSave;
            _slip?.RemoveFromHierarchy();
            _menu?.RemoveFromHierarchy();
            // 밤을 마친 뒤에는 해가 뜬 호수에서 시작한다. 먹 바탕의 흰 자국이 흰 종이의 먹으로 뒤집힌다
            EnableInClassList("day", done);
            var name = Ui.Box("cover__in", new BrushName(101, Words.Title, 196), new Down("cover__sub", 33, Words.Subtitle).Rubbed(Rub.Small, 102));
            Insert(0, _slip = Ui.Box("cover", new Takbon(host.Art.rubbing, 18, done ? 4 : 9, done), Ui.Box("cover__frame").Rubbed(Rub.Line, 103), name));

            const float Where = 196;
            var wide = new List<float> { KeyCell.Wide };
            if (!_new) wide.Add(Where);
            wide.Add(KeyCell.Wide);
            if (!Web.On) wide.Add(KeyCell.Wide);
            _menu = new Jeonggan(104, wide.ToArray(), new[] { KeyCell.KeyHigh, KeyCell.NameHigh }, false, true);
            _menu.Line = done ? Palette.Ground : Palette.Mark;
            _menu.AddToClassList("tools");
            KeyCell.Put(_menu, "", _new ? "시작" : "이어서", out var seal).Press(host.Begin);
            seal.Show(true);
            if (!_new)
            {
                string season = done ? "해가 떴다" : g.Act.Season, how = done ? "" : g.InFinale ? g.Perm.bell + " / " + Content.BellCount : Words.Stone + " " + g.Perm.stones + " / " + Content.StonesPerAct;
                _menu.Put(Ui.Box("key-cell", Ui.Text(Num.Span(g.Stats.playSeconds), "key-cell__k")), Ui.Box("where", Ui.Text(season, "where__season"), how == "" ? null : Ui.Text(how, "where__how"))).Press(host.Begin);
            }
            KeyCell.Put(_menu, "Esc", "설정", out _).Press(() => _ui.Open(_ui.Settings));
            if (!Web.On) KeyCell.Put(_menu, "", "끝내기", out _).Press(_ui.Quit);
            Add(_menu);
            _slip.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        /// <param name="lake">손이 짚을 물 위의 자리. 화면 좌표다.</param>
        public void Tick(float dt, Vector2 lake, bool show)
        {
            // 소매까지 보이게 화면 아래에서 띄운다
            float low = contentRect.height - 130;
            if (low > 0) lake.y = Mathf.Min(lake.y, low);
            // 처음 하는 이에게만 물을 두드리는 손을 보인다
            if (show && _new) _hand.Aim(Move.Tap, lake);
            else _hand.Off();
            _hand.Tick(dt);
        }
    }
}
