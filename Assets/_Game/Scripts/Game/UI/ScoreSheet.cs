using System;
using UnityEngine;
using UnityEngine.UIElements;
using Maengnori.Core;

namespace Maengnori.UI
{
    /// <summary>
    /// 악보. 상점이 놓이던 자리에 정간보 한 장을 편다. 음을 고르고 칸을 누르면 호수가 적은 대로 울린다.
    /// 조각배의 사람과 되찾은 옛 노래도 같은 칸으로 돌아온다.
    /// </summary>
    public sealed class ScoreSheet : VisualElement
    {
        const float Wide = 64, Head = 40, Gap = 15, Picks = 88 + Gap + 38 + Gap;

        readonly GameUi _ui;
        readonly GameHost _host;
        readonly VisualElement _mine, _old, _play, _picks, _found;
        readonly VisualElement[] _tones = new VisualElement[LakeParams.Tones], _bands = new VisualElement[Content.Instruments.Length];
        readonly VisualElement _wipe;
        readonly Way _way = new Way(), _gain = new Way();
        readonly ScoreGrid _grid;
        /// <summary>지금 고른 음. 0이면 지운다.</summary>
        int _pick = Score.Note(0, 1);
        int _seenPhrases = -1;

        Game G => _host.Game;

        /// <summary>시범 손이 짚을 칸.</summary>
        public VisualElement FirstCell => _grid.Spot;

        public ScoreSheet(GameUi ui)
        {
            _ui = ui;
            _host = ui.Host;
            Ui.Classes(this, "shop score");
            pickingMode = PickingMode.Position;
            var sheet = new Takbon(_host.Art.rubbing, 17);
            sheet.AddToClassList("shop__sheet");
            Add(sheet);
            var body = Ui.Box("score__body");
            Add(body);

            var pages = new Jeonggan(141, new[] { 84f, 84 }, new[] { Head });
            _mine = Cell(pages, Words.MyTune, () => Turn(false));
            _old = Cell(pages, Words.OldTune, () => Turn(true), () => G.Perm.phrases != 0);
            var does = new Jeonggan(147, new[] { 78f, 62 }, new[] { Head });
            _play = Cell(does, "울리기", () => { G.Perm.scoreOn = !G.Perm.scoreOn; UiSound.Click(); Refresh(); });
            Cell(does, "닫기", () => _ui.ToggleScore());
            _ui.Tip.Attach(_old, Side.Left, t =>
            {
                if (G.Perm.phrases != 0) t.Name(Words.OldTune).Say(Words.Found, G.PhraseCount + " / " + Score.Phrases.Length).Say(Words.AllEcho, "+" + Num.Percent(Game.PhraseGain * G.PhraseCount));
                else t.Note("조각배의 가락을 받으면 돌아온다");
            });
            body.Add(Ui.Box("score__head", pages, does));

            var tones = new Jeonggan(142, Jeonggan.Even(LakeParams.Tones, Wide), new[] { 50f, 38 });
            for (int t = 0; t < _tones.Length; t++)
            {
                int k = t;
                _tones[t] = tones.Put(Ui.Box("score__tone", new Rosette(t, "score__flower")), Ui.Box("score__name", Ui.Text(Content.Tones[t].Name)));
                _tones[t].Press(() => Pick(Score.Note(k, 1)), () => G.ToneUnlocked(k));
                _ui.Tip.Attach(_tones[t], Side.Left, tip =>
                {
                    if (!G.ToneUnlocked(k)) { tip.Name(Content.Tones[k].Name).Note(Words.Whenever(G, Content.Tones[k].Stage) + " 적을 수 있다"); return; }
                    tip.Name(Content.Tones[k].Name).Play(Scene.Song).Note("또 누르면 높낮이가 바뀐다").Say("오른쪽 단추", "지우기");
                });
            }
            var bands = new Jeonggan(143, Jeonggan.Even(LakeParams.Tones, Wide), new[] { 38f });
            for (int i = 0; i < _bands.Length; i++)
            {
                int k = i;
                _bands[i] = Cell(bands, Content.Instruments[i].Name, () => Pick(Score.Band(k)), () => G.InstrumentUnlocked(k));
                _ui.Tip.Attach(_bands[i], Side.Left, tip =>
                {
                    if (!G.InstrumentUnlocked(k)) return;
                    tip.Name(Content.Instruments[k].Name).Play(Scenes.Of((InstrumentId)k)).Note("맥이 모자라면 쉰다").Say("쓰는 맥", Num.Percent(Content.Instruments[k].PulseCost));
                });
            }
            _wipe = Cell(bands, "지우개", () => Pick(0));
            _picks = Ui.Box("score__picks", tones, bands);
            _found = Ui.Box("score__picks", Ui.Box("score__found", _way, _gain).Rubbed(Rub.Small, 144));
            body.Add(_picks);
            body.Add(_found);

            body.Add(_grid = new ScoreGrid(_ui, () => _pick));
            RegisterCallback<GeometryChangedEvent>(_ => Measure());
        }

        static VisualElement Cell(Jeonggan table, string word, Action act, Func<bool> can = null) => table.Put(Ui.Box("amount", Ui.Text(word))).Press(act, can);

        void Pick(int code)
        {
            _pick = code;
            if (code == 0 || Score.IsBand(code)) UiSound.Click();
            else UiSound.Note?.Invoke(code);
            Refresh();
        }

        void Turn(bool old)
        {
            G.Perm.scoreOld = old;
            UiSound.Play?.Invoke("page");
            Refresh();
        }

        /// <summary>칸의 높이를 화면에 맞춘다. 글자를 키우거나 창이 낮으면 줄어든다.</summary>
        void Measure()
        {
            if (parent == null) return;
            float room = parent.resolvedStyle.height - 24 - Head - Gap - Picks - 34;
            if (room > 0) _grid.High = Mathf.Clamp(Mathf.Floor(room / Score.Rows), 30, 58);
        }

        public void Refresh()
        {
            bool old = G.OldSong;
            _mine[0].EnableInClassList("cell--on", !old);
            _old[0].EnableInClassList("cell--on", old);
            _old[0][0].visible = G.Perm.phrases != 0;
            _play[0].EnableInClassList("cell--on", G.Perm.scoreOn);
            _picks.Show(!old);
            _found.Show(old);
            for (int t = 0; t < _tones.Length; t++)
            {
                bool open = G.ToneUnlocked(t);
                _tones[t].EnableInClassList("col--empty", !open);
                _tones[t][0][0].visible = _tones[t][1][0].visible = open;
                _tones[t][1].EnableInClassList("cell--on", open && Score.IsNote(_pick) && Score.ToneOf(_pick) == t);
            }
            for (int i = 0; i < _bands.Length; i++)
            {
                bool open = G.InstrumentUnlocked(i);
                _bands[i].EnableInClassList("col--empty", !open);
                _bands[i][0][0].visible = open;
                _bands[i][0].EnableInClassList("cell--on", open && _pick == Score.Band(i));
            }
            _wipe[0].EnableInClassList("cell--on", _pick == 0);
            _way.Set(Words.Found, G.PhraseCount + " / " + Score.Phrases.Length, G.PhraseCount / (float)Score.Phrases.Length);
            _gain.Set(Words.AllEcho, "+" + Num.Percent(Game.PhraseGain * G.PhraseCount), 0);
            _grid.Refresh();
        }

        /// <summary>저장을 새로 열었다.</summary>
        public void Forget()
        {
            _pick = Score.Note(0, 1);
            _seenPhrases = -1;
        }

        float _slow;

        public void Tick(float dt)
        {
            _slow -= dt;
            if (_slow <= 0 || _seenPhrases != G.Perm.phrases)
            {
                _slow = 0.25f;
                _seenPhrases = G.Perm.phrases;
                Refresh();
            }
            _grid.Tick(dt);
        }
    }

    /// <summary>열두 칸 네 줄의 정간. 음은 글자로, 높낮이는 글자 왼쪽의 방점으로 적는다. 위에 찍으면 높고 아래에 찍으면 낮다.</summary>
    public sealed class ScoreGrid : VisualElement
    {
        const float Wide = 80, Thick = 3.2f, Thin = 1.4f, Pad = 5;

        // 되찾은 자리에 돌아오는 노랫말. 칸마다 한 글자
        const string Lyric = "아리랑아리랑아라리요..아리랑고개로넘어간다..나를.버리고가시는님.은십리도못가서발병난다..";

        readonly GameUi _ui;
        readonly Func<int> _pick;
        readonly Label[] _notes = new Label[Score.Halves], _words = new Label[Score.Cells];
        readonly int[] _codes = new int[Score.Halves];
        readonly VisualElement _at, _over, _ink, _lines, _spot;
        readonly Down[] _late = new Down[2];
        float _high = 52;
        int _cols = -1, _now = -1, _hover = -1, _stroke = -1, _button;
        bool _old, _dirty = true;

        Game G => _ui.Host.Game;
        public VisualElement Spot => _spot;

        public float High
        {
            set
            {
                if (Mathf.Approximately(_high, value)) return;
                _high = value;
                _dirty = true;
            }
        }

        public ScoreGrid(GameUi ui, Func<int> pick)
        {
            _ui = ui;
            _pick = pick;
            AddToClassList("score__grid");
            style.width = Wide * Score.Columns;
            var cells = Ui.Box("fill").Rubbed(Rub.Small, 145);
            cells.Add(_over = Ui.Box("score__over"));
            cells.Add(_at = Ui.Box("score__at"));
            cells.Add(_ink = Ui.Box("fill"));
            _ink.generateVisualContent += Dots;
            for (int i = 0; i < _words.Length; i++) cells.Add(_words[i] = Ui.Text(Lyric[i] == '.' ? "" : Lyric[i].ToString(), "score__word"));
            for (int i = 0; i < _notes.Length; i++) cells.Add(_notes[i] = Ui.Text("", "score__note"));
            for (int i = 0; i < 2; i++) cells.Add(_late[i] = new Down("score__late", 24));
            Add(cells);
            _lines = Ui.Box("jeong__lines").Rubbed(Rub.Line, 146);
            _lines.generateVisualContent += Rules;
            Add(_lines);
            Add(_spot = Ui.Box("score__spot"));
            pickingMode = PickingMode.Position;
            RegisterCallback<PointerDownEvent>(Down);
            RegisterCallback<PointerMoveEvent>(Move);
            RegisterCallback<PointerUpEvent>(e => { if (this.HasPointerCapture(e.pointerId)) this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(_ => _stroke = -1);
            RegisterCallback<PointerLeaveEvent>(_ => Hover(-1));
        }

        // ─── 자리 ─────────────────────────────────────────────────────

        Rect At(int cell) => new Rect((Score.Columns - 1 - cell / Score.Rows) * Wide, cell % Score.Rows * _high, Wide, _high);

        int CellAt(Vector2 p)
        {
            int c = Score.Columns - 1 - Mathf.FloorToInt(p.x / Wide), r = Mathf.FloorToInt(p.y / _high);
            return c < 0 || c >= Score.Columns || r < 0 || r >= Score.Rows ? -1 : c * Score.Rows + r;
        }

        static void Place(VisualElement e, float x, float y, float w, float h)
        {
            e.style.left = x;
            e.style.top = y;
            e.style.width = w;
            e.style.height = h;
        }

        // ─── 적기 ─────────────────────────────────────────────────────

        bool Open(int cell) => cell >= 0 && cell < G.ScoreColumns * Score.Rows;

        void Down(PointerDownEvent e)
        {
            int cell = CellAt(e.localPosition);
            if (cell < 0 || e.button > 1) return;
            e.StopPropagation();
            if (_old)
            {
                // 옛 노래는 고쳐 적지 못한다. 돌아온 음만 짚어 들어 본다
                int code = G.ScoreCode(cell * 2);
                if (code == 0) code = G.ScoreCode(cell * 2 + 1);
                if (code != 0) UiSound.Note?.Invoke(code);
                return;
            }
            if (!Open(cell)) { UiSound.Deny(); return; }
            int pick = _pick(), was = G.Perm.score[cell];
            _button = e.button;
            _stroke = _button == 1 || pick == 0 ? 0 : Score.Next(was, pick);
            this.CapturePointer(e.pointerId);
            Write(cell);
        }

        void Move(PointerMoveEvent e)
        {
            int cell = CellAt(e.localPosition);
            Hover(!_old && Open(cell) ? cell : -1);
            if (_stroke < 0 || !this.HasPointerCapture(e.pointerId)) return;
            // 누른 채 끌면 지나는 칸마다 같은 것을 적는다
            if ((e.pressedButtons & (1 << _button)) == 0) { this.ReleasePointer(e.pointerId); return; }
            if (Open(cell)) Write(cell);
        }

        void Write(int cell)
        {
            if (!G.WriteScore(cell, _stroke)) return;
            if (Score.IsNote(_stroke)) UiSound.Note?.Invoke(_stroke);
            else UiSound.Play?.Invoke(_stroke == 0 ? "wipe" : "click");
            Refresh();
        }

        void Hover(int cell)
        {
            if (_hover == cell) return;
            _hover = cell;
            _over.Show(cell >= 0);
            if (cell < 0) return;
            var r = At(cell);
            Place(_over, r.x, r.y, r.width, r.height);
        }

        // ─── 그리기 ───────────────────────────────────────────────────

        public void Refresh()
        {
            bool old = G.OldSong;
            int cols = old ? Score.Columns : G.ScoreColumns;
            bool layout = _dirty || old != _old || cols != _cols;
            _dirty = false;
            _old = old;
            _cols = cols;
            if (layout)
            {
                style.height = _high * Score.Rows;
                var first = At(0);
                Place(_spot, first.x, first.y, first.width, first.height);
                // 다음에 열릴 줄에만 때를 적는다
                bool more = cols < Score.Columns;
                for (int i = 0; i < 2; i++) _late[i].Show(more);
                if (more)
                {
                    var (a, b) = Words.When(G, Game.ScoreStage + cols * 4);
                    _late[0].Set(a);
                    _late[1].Set(b);
                    float x = (Score.Columns - 1 - cols) * Wide;
                    Place(_late[0], x + Wide * 0.5f, 0, 30, _high * Score.Rows);
                    Place(_late[1], x + Wide * 0.5f - 30, 0, 30, _high * Score.Rows);
                }
                _lines.MarkDirtyRepaint();
                if (_now >= 0) _words[_now].style.color = StyleKeyword.Null;
                _now = -2;
                Hover(-1);
            }
            bool ink = layout;
            for (int cell = 0; cell < Score.Cells; cell++)
            {
                int a = cell * 2, b = a + 1, first = G.ScoreCode(a), second = G.ScoreCode(b);
                if (!old) { first = cell < cols * Score.Rows ? G.Perm.score[cell] : 0; second = 0; }
                if (layout || _codes[a] != first || _codes[b] != second)
                {
                    _codes[a] = first;
                    _codes[b] = second;
                    ink = true;
                    var r = At(cell);
                    float left = old ? 26 : 0;
                    bool two = second != 0;
                    Note(a, first, r.x + left, r.y, r.width - left, two ? r.height * 0.5f : r.height, two);
                    Note(b, second, r.x + left, r.y + r.height * 0.5f, r.width - left, r.height * 0.5f, true);
                    _words[cell].Show(old && (G.Recovered(a) || G.Recovered(b)));
                    Place(_words[cell], r.x + 3, r.y, 26, r.height);
                }
            }
            if (ink) _ink.MarkDirtyRepaint();
            if (_now >= 0) Mark(_now);
        }

        /// <summary>지나는 칸을 뒤집는다. 빈 칸이면 바탕만 조금 밝아진다. 그 칸에 막 적거나 지웠을 때도 부른다.</summary>
        void Mark(int cell)
        {
            bool any = _codes[cell * 2] != 0 || _codes[cell * 2 + 1] != 0;
            _at.EnableInClassList("score__at--note", any);
            if (!any) return;
            Tint(cell * 2, true);
            Tint(cell * 2 + 1, true);
            _words[cell].style.color = Palette.Ground;
        }

        void Note(int half, int code, float x, float y, float w, float h, bool small)
        {
            var l = _notes[half];
            l.Show(code != 0);
            if (code == 0) return;
            l.Set(Score.IsBand(code) ? Content.Instruments[Score.InstrumentOf(code)].Name.Substring(0, 1) : Content.Tones[Score.ToneOf(code)].Name);
            l.style.fontSize = small ? Mathf.Min(21, _high * 0.42f) : Mathf.Min(30, _high * 0.62f);
            Tint(half, false);
            Place(l, x, y, w, h);
        }

        static Color Hue(int code) => Score.IsNote(code) ? Palette.Tones[Score.ToneOf(code)] : Palette.Mark;

        void Tint(int half, bool now) => _notes[half].style.color = now ? Palette.Ground : Hue(_codes[half]);

        public void Tick(float dt)
        {
            int half = G.ScoreHalf, cell = half < 0 ? -1 : half / 2;
            if (cell == _now) return;
            if (_now >= 0) { Tint(_now * 2, false); Tint(_now * 2 + 1, false); _words[_now].style.color = StyleKeyword.Null; }
            _now = cell;
            _at.Show(cell >= 0);
            _ink.MarkDirtyRepaint();
            if (cell < 0) return;
            var r = At(cell);
            Place(_at, r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            Mark(cell);
        }

        void Dots(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            for (int half = 0; half < _codes.Length; half++)
            {
                int code = _codes[half];
                if (!Score.IsNote(code) || Score.OctaveOf(code) == 1) continue;
                var r = At(half / 2);
                bool two = _codes[half / 2 * 2 + 1] != 0;
                float size = two ? Mathf.Min(21, _high * 0.42f) : Mathf.Min(30, _high * 0.62f), h = two ? r.height * 0.5f : r.height;
                float y = r.y + (two && half % 2 == 1 ? h : 0) + h * 0.5f, x = r.x + (_old ? 26 : 0) + (r.width - (_old ? 26 : 0)) * 0.5f;
                p.fillColor = half / 2 == _now ? Palette.Ground : Hue(code);
                p.BeginPath();
                p.Arc(new Vector2(x - size * 0.68f, y + (Score.OctaveOf(code) == 2 ? -1 : 1) * size * 0.30f), size * 0.085f + 0.8f, 0, 360);
                p.Fill();
            }
        }

        void Rules(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = Palette.Mark;
            float w = Wide * Score.Columns, h = _high * Score.Rows;
            void Rule(float x0, float y0, float x1, float y1, float wide)
            {
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(new Vector2(Pad + x0, Pad + y0));
                p.LineTo(new Vector2(Pad + x1, Pad + y1));
                p.Stroke();
            }
            // 아직 열리지 않은 줄에는 칸을 긋지 않는다
            float from = (Score.Columns - Mathf.Max(0, _cols)) * Wide;
            for (int r = 1; r < Score.Rows; r++) Rule(from, r * _high, w, r * _high, r % 3 == 0 ? Thick : Thin);
            for (int c = 1; c < Score.Columns; c++) Rule(c * Wide, 0, c * Wide, h, c * Wide >= from ? Thick : Thin);
            Rule(-1.5f, 0, w + 1.5f, 0, Thick);
            Rule(-1.5f, h, w + 1.5f, h, Thick);
            Rule(0, 0, 0, h, Thick);
            Rule(w, 0, w, h, Thick);
        }
    }

    /// <summary>
    /// 조각배 곁에 띄우는 좁은 종이. 부르는 마디의 음 수만큼 칸을 긋고, 부르는 자리를 짚어 가다가
    /// 바르게 받을 때마다 글자가 적힌다. 물에 뜬 꽃에는 음의 이름을 붙인다.
    /// </summary>
    public sealed class PhraseStrip : VisualElement
    {
        const float Wide = 34, High = 30;

        readonly VisualElement _strip, _at, _lines, _cells;
        readonly Label[] _notes = new Label[Score.MostNotes], _names = new Label[LakeParams.Tones];
        float _alpha;
        int _n, _shown = -1, _now = -2;

        public PhraseStrip()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("fill");
            Add(_strip = Ui.Box("phrase", Ui.Box("jeong__ink")));
            _strip.style.width = Wide;
            _strip.Add(_cells = Ui.Box("fill", _at = Ui.Box("score__at score__at--note")).Rubbed(Rub.Small, 151));
            for (int i = 0; i < _notes.Length; i++)
            {
                _cells.Add(_notes[i] = Ui.Text("", "score__note phrase__note"));
                _notes[i].style.top = i * High;
                _notes[i].style.width = Wide;
                _notes[i].style.height = High;
            }
            _at.style.left = 2;
            _at.style.width = Wide - 4;
            _at.style.height = High - 4;
            _strip.Add(_lines = Ui.Box("jeong__lines").Rubbed(Rub.Line, 152));
            _lines.generateVisualContent += Rules;
            for (int i = 0; i < _names.Length; i++) Add(_names[i] = Ui.Text("", "phrase__name"));
        }

        void Rules(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = Palette.Mark;
            void Rule(float x0, float y0, float x1, float y1, float wide)
            {
                p.lineWidth = wide;
                p.BeginPath();
                p.MoveTo(new Vector2(5 + x0, 5 + y0));
                p.LineTo(new Vector2(5 + x1, 5 + y1));
                p.Stroke();
            }
            float h = _n * High;
            for (int i = 1; i < _n; i++) Rule(0, i * High, Wide, i * High, 1.4f);
            Rule(-1, 0, Wide + 1, 0, 3);
            Rule(-1, h, Wide + 1, h, 3);
            Rule(0, 0, 0, h, 3);
            Rule(Wide, 0, Wide, h, 3);
        }

        public void Tick(float dt, Game g, Camera cam, bool on)
        {
            var b = g.Boat;
            bool live = on && g.BoatSings;
            _alpha = Mathf.MoveTowards(_alpha, live ? 1 : 0, dt / 0.4f);
            this.Show(_alpha > 0);
            style.opacity = _alpha;
            if (_alpha <= 0 || !g.BoatHere) return;

            if (_n != g.PhraseNotes)
            {
                _n = g.PhraseNotes;
                _strip.style.height = _n * High;
                _shown = -1;
                _lines.MarkDirtyRepaint();
            }
            float s = g.BoatScale;
            // 맨 오른쪽 꽃보다 바깥에 두어야 배가 위쪽에 멎어 종이가 내려와도 꽃을 가리지 않는다
            float side = Mathf.Max(1.55f, (g.BlossomCount - 1) * 0.775f + 0.8f) * s;
            var at = RuntimePanelUtils.CameraTransformWorldToPanel(panel, new Vector3(b.X + side, 1.0f * s, b.Y), cam);
            _strip.style.left = at.x;
            // 위쪽에는 울림과 연쇄가 적혀 있다
            _strip.style.top = Mathf.Max(178, at.y - _n * High * 0.62f);

            int told = b.Phase == BoatPhase.Thanks ? _n : b.Phase == BoatPhase.Listening ? b.Step : 0;
            int now = b.Phase == BoatPhase.Singing ? b.Step - 1 : b.Phase == BoatPhase.Listening ? b.Step : -1;
            if (told != _shown)
            {
                _shown = told;
                for (int i = 0; i < _notes.Length; i++)
                {
                    bool seen = i < told;
                    _notes[i].Show(seen);
                    if (!seen) continue;
                    int tone = Score.ToneOf(g.PhraseCode(i));
                    _notes[i].Set(Content.Tones[tone].Name);
                    _notes[i].style.color = Palette.Tones[tone];
                }
            }
            if (now != _now)
            {
                _now = now;
                _at.Show(now >= 0);
                _at.style.top = Mathf.Max(0, now) * High + 2;
            }
            // 듣는 중에는 받을 칸이 숨 쉬듯 깜박인다
            _at.style.opacity = b.Phase == BoatPhase.Listening ? 0.25f + 0.25f * Mathf.Cos(b.Age * 3.6f) : 0.9f;

            for (int i = 0; i < _names.Length; i++)
            {
                bool there = i < g.BlossomCount;
                _names[i].Show(there);
                if (!there) continue;
                int tone = g.BlossomTone(i);
                g.BlossomPosition(i, out float x, out float y);
                var q = RuntimePanelUtils.CameraTransformWorldToPanel(panel, new Vector3(x, 0.02f, y - 0.52f * s), cam);
                _names[i].Set(Content.Tones[tone].Name);
                _names[i].style.color = Palette.Tones[tone];
                _names[i].style.left = q.x - 30;
                _names[i].style.top = q.y - 11;
            }
        }
    }
}
