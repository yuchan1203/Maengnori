using UnityEngine;
using UnityEngine.UIElements;

namespace Maengnori.UI
{
    /// <summary>이야기의 그림과 말, 그리고 장막. 시간은 StoryDirector가 잰다.</summary>
    public sealed class StoryOverlay : VisualElement
    {
        readonly VisualElement _veil, _skip, _words, _big, _bigRow;
        readonly Label _line, _bigA;
        readonly SignIcon _bigSign, _skipSign;
        readonly Worth _worth;
        readonly Scroll _scroll;
        readonly KeepsakeIcon _keep;
        readonly InkWash _wash, _skipWash;
        float _veilNow, _veilTo, _veilSpeed = 1, _sway;
        bool _skippable;

        public StoryOverlay()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_veil = Ui.Box("fill veil"));
            Add(_big = Ui.Box("big", _bigSign = new SignIcon(Sign.Night, 120), _bigA = Ui.Text("", "big__a"), _bigRow = Ui.Box("big__row")));
            Add(_words = Ui.Box("epitaph", _scroll = new Scroll(), Ui.Box("epitaph__say", _wash = new InkWash(NightInk), _keep = new KeepsakeIcon(54),
                _line = Ui.Text("", "epitaph__text"), _worth = new Worth(Sign.Echo, "epitaph__sub", 24).Of(Palette.Gold))));
            Add(_skip = Ui.Box("skip", _skipWash = new InkWash(NightInk), _skipSign = new SignIcon(Sign.Next, 38)));
            _line.style.opacity = _worth.style.opacity = _big.style.opacity = _wash.style.opacity = _keep.style.opacity = 0;
            _skip.style.opacity = 0;
            _keep.Show(false);
            _worth.Show(false);
        }

        internal static readonly Color NightInk = Ink.A(Palette.Shade, 0.90f), DayWash = Ink.A(Palette.DayPaper, 0.84f);

        /// <summary>상점이 열려 있으면 그만큼 비켜 호수 가운데에 글을 놓는다.</summary>
        public void Beside(float panel) => _words.style.right = panel;

        /// <summary>해가 뜨면 글씨를 종이 위의 먹빛으로 바꾼다.</summary>
        public void Day(bool on)
        {
            _wash.Tint = _skipWash.Tint = on ? DayWash : NightInk;
            _skipSign.Tint = on ? Palette.DayInk : Palette.Paper;
            EnableInClassList("day", on);
        }

        /// <summary>두루마리를 펴고 그림 한 겹을 새로 긋는다.</summary>
        public void Paint(int act, int layer)
        {
            _words.AddToClassList("epitaph--scroll");
            _scroll.Open(act, layer);
            UiSound.Play?.Invoke("scroll");
        }

        public void RollUp()
        {
            if (_scroll.Shown) UiSound.Play?.Invoke("roll");
            _scroll.Close();
        }

        public void Line(string text, string worth = "", int keepsake = -1)
        {
            _line.text = text;
            _line.style.opacity = 1;
            _wash.style.opacity = 1;
            if (!_scroll.Shown) _words.RemoveFromClassList("epitaph--scroll");
            _worth.Show(worth != "");
            _worth.Set(worth);
            _worth.style.opacity = worth == "" ? 0 : 1;
            _keep.Show(keepsake >= 0);
            // 타종 단추를 가리지 않게 한 줄 위로 올린다
            _words.EnableInClassList("epitaph--bell", keepsake >= 0);
            if (keepsake < 0) return;
            _keep.Set(keepsake);
            _keep.style.opacity = 1;
        }

        public void HideLine()
        {
            _line.style.opacity = _wash.style.opacity = _worth.style.opacity = _keep.style.opacity = 0;
        }

        /// <summary>계절과 밤이 바뀔 때 크게 거는 이름.</summary>
        public void Big(Sign sign, string a, params VisualElement[] bits)
        {
            _bigSign.Show(true);
            _bigSign.Sign = sign;
            _bigSign.Tint = Palette.Paper;
            _bigA.Show(true);
            _bigA.text = a;
            Row(bits);
        }

        /// <summary>끝에 거는 놀이의 이름.</summary>
        public void BigLogo()
        {
            _bigSign.Show(false);
            _bigA.Show(false);
            Row(new Logo("logo--end"));
        }

        void Row(params VisualElement[] bits)
        {
            _bigRow.Clear();
            foreach (var b in bits) if (b != null) _bigRow.Add(b);
            _big.style.opacity = 1;
        }

        public void HideBig() => _big.style.opacity = 0;

        public void Veil(float to, float seconds)
        {
            _veilTo = to;
            _veilSpeed = Mathf.Abs(to - _veilNow) / Mathf.Max(0.01f, seconds);
        }

        public void Skippable(bool on)
        {
            _skippable = on;
            _skip.style.opacity = on ? 1 : 0;
        }

        public void Clear_()
        {
            HideLine();
            HideBig();
            RollUp();
            Skippable(false);
            Day(false);
            Veil(0, 0.6f);
        }

        public void Tick(float dt)
        {
            _veilNow = Mathf.MoveTowards(_veilNow, _veilTo, _veilSpeed * dt);
            _veil.style.opacity = _veilNow;
            _scroll.Tick(dt);
            if (!_skippable) return;
            // 넘기는 쪽으로 천천히 오간다
            _sway += dt;
            _skipSign.style.translate = new Translate(Mathf.Sin(_sway * 3) * 5, 0);
        }
    }

    public sealed class TitleScreen : VisualElement
    {
        readonly VisualElement _state, _start;
        readonly Worth _what, _time;
        readonly SignIcon _season;
        readonly InkWash _under;
        readonly GhostHand _hand;

        public TitleScreen(GameUi ui)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Classes(this, "fill title");
            Add(new Logo("logo--title"));
            Add(_start = Ui.Box("title__start",
                _state = Ui.Box("title__state", _season = new SignIcon(Sign.LateSummer, 34), _what = new Worth(Sign.Stone, "title__v", 26), _time = new Worth(Sign.Time, "title__v", 26))));
            Add(_hand = new GhostHand());
            // 후반에는 이 자리까지 연꽃이 찬다
            _under = new InkWash(StoryOverlay.NightInk);
            _under.AddToClassList("title__wash");
            Add(Ui.Box("title__menu", _under,
                Ui.Icon(Sign.Gear, "", () => { UiSound.Click(); ui.Open(ui.Settings); }),
                Ui.Icon(Sign.Door, "", ui.Quit)));
        }

        public void Refresh(GameHost host)
        {
            var g = host.Game;
            bool done = g.Perm.finished;
            // 밤을 마친 뒤에는 해가 뜬 호수에서 시작한다. 흰 그림은 밝은 하늘에 묻히므로 먹빛으로 바꾼다
            EnableInClassList("day", done);
            _under.Tint = done ? StoryOverlay.DayWash : StoryOverlay.NightInk;
            _state.Show(host.HadSave);
            var ink = done ? Palette.DayInk : Palette.Paper;
            _season.Sign = done ? Sign.Sunrise : Signs.Season(g.Perm.act);
            _season.Tint = ink;
            _what.Of(ink).Icon.Sign = g.InFinale ? Sign.NewYear : Sign.Stone;
            _what.Set(g.InFinale ? g.Perm.bell + " / " + Core.Content.BellCount : g.Perm.stones + " / " + Core.Content.StonesPerAct);
            _what.Show(!done);
            _time.Of(ink).Set(Core.Num.Time(g.Stats.playSeconds));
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
