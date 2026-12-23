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
        readonly VisualElement _veil, _skip, _verse, _lines, _night, _logo;
        readonly InkWash _skipWash, _verseWash, _nightWash;
        readonly Stele _stele;
        readonly Slip _slip;
        readonly BrushName _season;
        readonly Label _nightName, _nightGain, _nightKoan;
        readonly VisualElement _gainRow, _koanRow;
        readonly Ledger _sums;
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
            Add(_verse = Ui.Box("verse", _verseWash = new InkWash(Ink.A(Palette.Shade, 0.55f)), (_lines = Ui.Box("verse__in")).Rubbed(Rub.Small, 71)));
            Add(_veil = Ui.Box("fill veil"));
            Add(_season = new BrushName(23));
            _season.AddToClassList("story__season");
            _sums = new Ledger(74, 340);
            _gainRow = _sums.Row(52, (110, Ui.Box("night__k", Ui.Text(Words.Afterglow))), (0, Ui.Box(null, _nightGain = Ui.Text("", "night__v"))));
            _koanRow = _sums.Row(52, (110, Ui.Box("night__k", Ui.Text("화두"))), (0, Ui.Box(null, _nightKoan = Ui.Text("", "night__v"))));
            Add(_night = Ui.Box("night", _nightWash = new InkWash(NightInk), (_nightName = Ui.Text("", "night__name")).Rubbed(Rub.Big, 73), _sums));
            Add(_logo = new Logo("logo--end"));
            Add(_skip = Ui.Box("skip", _skipWash = new InkWash(NightInk), Ui.Box("skip__in", new Seal("skip__seal", 5), Ui.Text("넘기기", "skip__t")).Rubbed(Rub.Small, 75)));
            _skip.style.opacity = _night.style.opacity = _logo.style.opacity = _verse.style.opacity = 0;
            _season.Show(false);
        }

        internal static readonly Color NightInk = Ink.A(Palette.Shade, 0.90f), DayWash = Ink.A(Palette.DayPaper, 0.84f);

        /// <summary>상점이 열려 있으면 그만큼 비켜 호수 가운데에 글을 놓는다.</summary>
        public void Beside(float panel) => _panel = panel;

        /// <summary>해가 뜨면 글씨를 종이 위의 먹빛으로 바꾼다.</summary>
        public void Day(bool on)
        {
            _day = on;
            _skipWash.Tint = on ? DayWash : NightInk;
            _verseWash.Show(!on);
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
            var d = _day ? new Down("brush brush--3 verse__line", 0, text) : new Down("verse__line verse__line--night", 46, text);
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
        public void Call(int who) => _slip.Call(who, Content.BellLines[who]);

        // ─── 크게 거는 이름 ───────────────────────────────────────────

        /// <summary>새 계절의 이름을 크게 건다. 장막이 덮여 있으면 먹 위에 바로 선다.</summary>
        public void Season(string name)
        {
            _season.Set(name);
            _season.Show(true);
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
            _nightName.text = n + "번째 밤";
            _gainRow.Show(gain >= 1);
            _nightGain.Set("+" + Num.Format(gain));
            _koanRow.Show(koan > 0);
            _nightKoan.Set(Content.Koans[koan].Name);
            _sums.Show(gain >= 1 || koan > 0);
            _sums.Redraw();
            _night.style.opacity = 1;
        }

        /// <summary>끝에 거는 놀이의 이름.</summary>
        public void BigLogo() => _logo.style.opacity = 1;

        public void HideBig() => _night.style.opacity = _logo.style.opacity = 0;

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

    /// <summary>첫 화면. 이름과 저장한 데까지의 자취, 설정과 끝내기만 하늘에 바로 적는다. 상자는 두지 않는다.</summary>
    public sealed class TitleScreen : VisualElement
    {
        readonly VisualElement _state;
        readonly Label _where, _what, _time;
        readonly InkWash _menuWash;
        readonly GhostHand _hand;

        public TitleScreen(GameUi ui)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill title");
            Add(new Logo("logo--title"));
            Add(_state = Ui.Box("title__state", _where = Ui.Text("", "title__v"), _what = Ui.Text("", "title__v"), _time = Ui.Text("", "title__v")).Rubbed(Rub.Small, 103));
            Add(_hand = new GhostHand());
            // 후반에는 이 자리까지 연꽃이 찬다
            Add(Ui.Box("title__menu", _menuWash = new InkWash(StoryOverlay.NightInk), Menu("설정", () => { UiSound.Click(); ui.Open(ui.Settings); }), Menu("끝내기", ui.Quit)));
        }

        static VisualElement Menu(string word, System.Action act) => Ui.Box("title__b", new Down("title__word", 29, word).Rubbed(Rub.Small, 104)).Press(act);

        public void Refresh(GameHost host)
        {
            var g = host.Game;
            bool done = g.Perm.finished;
            // 밤을 마친 뒤에는 해가 뜬 호수에서 시작한다. 흰 글씨는 밝은 하늘에 묻히므로 먹빛으로 바꾼다
            EnableInClassList("day", done);
            _menuWash.Tint = done ? StoryOverlay.DayWash : StoryOverlay.NightInk;
            _state.Show(host.HadSave);
            _where.Set(done ? "해가 떴다" : g.InFinale ? "제야의 종" : g.Act.Season);
            _what.Show(!done);
            _what.Set(g.InFinale ? g.Perm.bell + " / " + Content.BellCount : Words.Stone + " " + g.Perm.stones + " / " + Content.StonesPerAct);
            _time.Set(Num.Span(g.Stats.playSeconds));
        }

        /// <param name="lake">손이 짚을 물 위의 자리. 화면 좌표다.</param>
        public void Tick(float dt, Vector2 lake, bool show)
        {
            // 소매까지 보이게 화면 아래에서 띄운다
            float low = contentRect.height - 130;
            if (low > 0) lake.y = Mathf.Min(lake.y, low);
            if (show) _hand.Aim(Move.Tap, lake);
            else _hand.Off();
            _hand.Tick(dt);
        }
    }
}
