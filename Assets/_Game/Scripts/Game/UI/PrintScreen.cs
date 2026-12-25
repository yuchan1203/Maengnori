using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>탁본 한 장을 이루는 종이. 왼쪽에 먹을 두드린 호수, 오른쪽 여백에 계절과 때를 내려 쓰고 낙관을 찍는다.</summary>
    public sealed class PrintPage : VisualElement
    {
        public PrintPage(RenderTexture ink, string season, string when)
        {
            AddToClassList("print");
            var lake = Ui.Box("print__ink");
            lake.style.backgroundImage = Background.FromRenderTexture(ink);
            Add(lake);
            // 도장은 새긴 글자가 희게 남는다
            var seal = Ui.Box("print__seal", new BrushName(-1, Words.Title, 58)).Rubbed(Rub.Torn, 142);
            Add(Ui.Box("print__side", new BrushName(141, season, season.Length == 1 ? 190 : season.Length == 2 ? 150 : 116), new Down("print__when", 31, when).Rubbed(Rub.Small, 143), Ui.Box("grow"), seal));
        }
    }

    /// <summary>방금 뜬 탁본을 보는 창. 마음에 들면 사진 폴더에 남긴다. 웹에서는 파일로 내려받는다.</summary>
    public sealed class PrintScreen : SheetScreen
    {
        const float Most = 820;

        readonly VisualElement _page, _keep;
        readonly Seal _seal;
        readonly Label _said;
        bool _kept, _waiting;

        public PrintScreen(GameUi ui) : base(ui)
        {
            var keys = KeyCell.Table(95.3f, 2, 92);
            keys.AddToClassList("leaf__close");
            _keep = KeyCell.Put(keys, Words.EnterKey, Words.Keep, out _seal).Press(Keep, () => !_kept);
            KeyCell.Put(keys, "Esc", "닫기", out _).Press(() => UI.Close());
            var side = Ui.Box("leaf__side", new BrushName(95, Words.Print), Ui.Box("grow"), keys);
            var leaf = Ui.Box("leaf", new Takbon(ui.Host.Art.rubbing, 19, 10), side, Ui.Box("print__shown", _page = Ui.Box("print__page"), _said = Ui.Text("", "print__said")));
            leaf.pickingMode = PickingMode.Position;
            Add(leaf);
        }

        /// <summary>창을 열기 전에 부른다. 창에 가리기 전의 호수를 뜬다.</summary>
        public void Take()
        {
            var g = G;
            bool over = g.Perm.finished;
            Host.Printer.Take(Words.Season(g), over ? "해 뜬 지 " + (g.Perm.days + 1) + "일째" : Words.Night(g.Perm.nights + 1));
            _page.style.backgroundImage = Background.FromRenderTexture(Host.Printer.Page);
            _waiting = false;
            Say(false, "");
            // 글자를 키우면 화면의 점이 줄어든다. 종이를 거기에 맞춘다
            var room = UI.Root.contentRect;
            float h = Mathf.Min(Most, room.height - 142, (room.width - 330) * Printer.High / Printer.Wide);
            _page.style.height = h;
            _page.style.width = h * Printer.Wide / Printer.High;
        }

        void Say(bool kept, string said)
        {
            _kept = kept;
            _seal.Show(!kept);
            _keep[1].EnableInClassList("cell--on", kept);
            _said.Set(said);
        }

        public void Keep()
        {
            if (_kept || !Host.Printer.Keep()) return;
            UiSound.Play?.Invoke("dab");
            _kept = _waiting = true;
            _seal.Show(false);
        }

        /// <summary>한 장을 다 적었거나 적지 못했다. 그사이 창을 닫았거나 다른 장을 떴으면 알림으로 알린다.</summary>
        public void Told(bool done)
        {
            // 내려받은 것은 브라우저가 스스로 알린다
            string said = !done ? Words.PrintLost : Web.On ? "" : Words.PrintKept;
            if (_waiting && UI.Showing(this)) Say(done, said);
            else if (said != "") UI.Toasts.Push(said);
            _waiting = false;
        }

        public override void Gone() => Host.Printer.Drop();
    }
}
