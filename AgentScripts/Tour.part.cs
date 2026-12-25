/// <summary>글쇠를 진짜 눌린 것처럼 보낸다. 규칙이 아니라 손이 닿는 길을 시험할 때 쓴다.</summary>
public static class Press
{
    static void Hit(UnityEngine.InputSystem.Key key) => GameHost.I.StartCoroutine(Tap(key));
    static IEnumerator Tap(UnityEngine.InputSystem.Key key)
    {
        // 에디터가 다른 창 뒤에 있으면 글쇠가 꺼져 있다. 누르는 동안만 켜 둔다
        var set = UnityEngine.InputSystem.InputSystem.settings;
        var back = set.backgroundBehavior;
        var way = set.editorInputBehaviorInPlayMode;
        set.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        set.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        UnityEngine.InputSystem.InputSystem.EnableDevice(kb);
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
        yield return null;
        yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
        yield return null;
        yield return null;
        set.backgroundBehavior = back;
        set.editorInputBehaviorInPlayMode = way;
    }
    static IEnumerator Click(Vector2 at)
    {
        var set = UnityEngine.InputSystem.InputSystem.settings;
        var back = set.backgroundBehavior;
        var way = set.editorInputBehaviorInPlayMode;
        set.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        set.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        UnityEngine.InputSystem.InputSystem.EnableDevice(mouse);
        for (int i = 0; i < 6; i++)
        {
            var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = at };
            if (i == 2 || i == 3) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, state);
            yield return null;
        }
        set.backgroundBehavior = back;
        set.editorInputBehaviorInPlayMode = way;
    }

    static void On(VisualElement e)
    {
        var all = e.panel.visualTree.layout;
        var c = e.worldBound.center;
        GameHost.I.StartCoroutine(Click(new Vector2(c.x / all.width * Screen.width, Screen.height - c.y / all.height * Screen.height)));
    }

    /// <summary>조각배가 부른 가락의 다음 꽃을 누른다.</summary>
    public static void Blossom()
    {
        var g = GameHost.I.Game;
        if (g.Boat.Step >= g.PhraseNotes) return;
        g.BlossomPosition(g.BlossomOf(Score.ToneOf(g.PhraseCode(g.Boat.Step))), out float x, out float y);
        GameHost.I.StartCoroutine(Click(GameHost.I.Cam.LakeToScreen(new Vector3(x, 0.1f, y))));
    }
    /// <summary>악보의 첫 칸, 그리고 도구 줄의 악보.</summary>
    public static void Cell() => On(GameHost.I.Ui.Sheet.FirstCell);
    public static void Tool() => On(GameHost.I.Ui.Hud.ToolScore);
    public static void Esc() => Hit(UnityEngine.InputSystem.Key.Escape);
    public static void Enter() => Hit(UnityEngine.InputSystem.Key.Enter);
    public static void Space() => Hit(UnityEngine.InputSystem.Key.Space);
    public static void A() => Hit(UnityEngine.InputSystem.Key.A);
    public static void B() => Hit(UnityEngine.InputSystem.Key.B);
    public static void D() => Hit(UnityEngine.InputSystem.Key.D);
    public static void P() => Hit(UnityEngine.InputSystem.Key.P);
    public static void Q() => Hit(UnityEngine.InputSystem.Key.Q);
    public static void S() => Hit(UnityEngine.InputSystem.Key.S);
    public static void One() => Hit(UnityEngine.InputSystem.Key.Digit1);
    public static void Two() => Hit(UnityEngine.InputSystem.Key.Digit2);
    public static void Three() => Hit(UnityEngine.InputSystem.Key.Digit3);
    public static void Four() => Hit(UnityEngine.InputSystem.Key.Digit4);
}

/// <summary>화면을 하나씩 만들어 찍는다. look.sh가 Debug.cs와 합쳐 돌린다. 그림은 Captures/look에 남는다.</summary>
public static class Tour
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string Dir = Path.GetFullPath(Application.dataPath + "/../Captures/look/");
    static GameHost H => GameHost.I;
    static Maengnori.UI.GameUi U => H.Ui;
    static string _step = "";

    static void Call(string s)
    {
        var bits = s.Split('.');
        typeof(Tour).Assembly.GetType(bits[0]).GetMethod(bits[1]).Invoke(null, null);
    }

    static void Set(object o, string name, object v) => o.GetType().GetField(name, Any).SetValue(o, v);
    static void Host(string name, bool v) => typeof(GameHost).GetProperty(name).SetValue(H, v);

    // ─── 켜고 끄기 ───

    /// <summary>시험용 저장을 쓰고 소리를 끈다. 빈 글을 주면 원래대로 돌린다. 놀이를 켜기 전에 부른다.</summary>
    public static string Save(string name)
    {
        UnityEditor.SessionState.SetString("maengnori.save", name);
        UnityEditor.EditorUtility.audioMasterMute = name != "";
        return "save=" + name;
    }

    public static string State() => "playing=" + UnityEditor.EditorApplication.isPlaying + " host=" + (H != null);

    // ─── 찍기 ───

    /// <summary>걸음마다 "이름|부를 것,부를 것|쪽지를 띄울 창 요소 차례" 꼴로 적고 ;로 잇는다. 뒤의 둘은 비워도 된다.</summary>
    public static string Go(string steps)
    {
        Directory.CreateDirectory(Dir);
        H.StartCoroutine(Run(steps.Split(';')));
        return "tour " + steps.Split(';').Length;
    }

    static IEnumerator Run(string[] steps)
    {
        foreach (string s in steps)
        {
            var p = s.Split('|');
            if (p.Length > 1 && p[1] != "")
                foreach (string call in p[1].Split(','))
                {
                    // 카메라가 옮겨 가는 동안처럼 그저 기다릴 때
                    if (call == "Wait") { yield return new WaitForSecondsRealtime(1); continue; }
                    Call(call);
                    yield return new WaitForSecondsRealtime(0.25f);
                }
            yield return new WaitForSecondsRealtime(0.9f);
            string cls = null;
            if (p.Length > 2 && p[2] != "")
            {
                var w = p[2].Split(' ');
                cls = w[0];
                DebugUi.Hover(cls, int.Parse(w[1]));
                yield return new WaitForSecondsRealtime(0.6f);
            }
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Dir + p[0] + ".png", shot.EncodeToPNG());
            UnityEngine.Object.Destroy(shot);
            if (cls != null) DebugUi.Hover(cls, -1);
        }
        File.WriteAllText(Dir + "done", "ok");
    }

    // ─── 화면 크기 ───

    static void Size(int n) { H.Game.Data.settings.uiScale = n; U.ApplySettings(); }
    public static void Size0() => Size(0);
    public static void Size1() => Size(1);
    public static void Size2() => Size(2);
    public static void Size3() => Size(3);
    /// <summary>4:3 화면의 폭을 흉내 낸다. 글자 크기를 바꾼 뒤에 부른다.</summary>
    public static void Narrow() { U.Root.style.right = StyleKeyword.Auto; U.Root.style.width = Mathf.Sqrt(0.75f) * 1920 / new[] { 0.88f, 1, 1.14f, 1.3f }[H.Game.Data.settings.uiScale]; }
    public static void Wide() { U.Root.style.right = 0; U.Root.style.width = StyleKeyword.Auto; }

    // ─── 창 ───

    public static void FirstNight() { var g = H.Game; g.Perm.nights = 0; g.Perm.afterglowTotal = g.Perm.afterglow = 0; g.Run.koan = 0; g.Run.echoTotal = 1; while (g.AfterglowGain < 3) g.Run.echoTotal *= 1.5; }
    public static void ActClear() { U.Close(); U.Still.ForAct(k => { }); U.Open(U.Still); }
    public static void Koan2() => Set(U.Still, "_koan", 2);
    public static void Vow() { H.Game.Run.koan = 3; H.Game.Perm.enlightened[1] = true; H.Game.MarkDirty(); }
    static void Stars(Func<int, int> level, double glow) { for (int i = 0; i < Content.Stars.Length; i++) H.Game.Perm.stars[i] = level(i); H.Game.Perm.afterglow = glow; H.Game.MarkDirty(); }
    public static void HalfStars() => Stars(i => i < 21 ? Math.Min(Content.Stars[i].Max, 1 + i % 4) : 0, 900);
    public static void AllStars() => Stars(i => Content.Stars[i].Max, 900);
    public static void Away() { U.Offline.Fill(1.234e21, 5400); U.Open(U.Offline); }
    public static void Pick() { U.Close(); H.Input.BeginStill(1); }
    public static void Unpick() => H.Input.CancelStill();
    public static void End() => U.Open(U.Ending);

    // ─── 첫 화면과 이야기 ───

    static void Title(bool saved) { Host("Started", false); Host("HadSave", saved); H.Cam.Cut(Shot.Title, true); U.Title.Refresh(H); }
    public static void Title() => Title(true);
    public static void TitleNew() => Title(false);
    public static void Untitle() { Host("Started", true); H.Cam.Cut(Shot.Play, true); }
    public static void Dawn() { H.Game.Perm.finished = true; H.Sky.Dawn = 1; U.Story.Day(true); H.Cam.Cut(Shot.Sunrise, true); }
    public static void Undawn() { H.Game.Perm.finished = false; H.Sky.Dawn = 0; U.Story.Day(false); H.Cam.Cut(Shot.Play, true); }
    /// <summary>끝을 본 뒤의 하루. 때(0 해돋이, 0.25 한낮, 0.47 해넘이, 0.75 한밤)와 지난 날을 정한다.</summary>
    static void Hour(float at, int days)
    {
        var p = H.Game.Perm;
        p.finished = true;
        p.hour = at;
        p.days = days;
        H.Sky.SetSeason(H.Game.SeasonNow, true);
        H.Sky.Follow();
        H.Cam.Cut(Shot.Play, true);
    }
    public static void Morning() => Hour(0.01f, 0);
    public static void NoonSpring() => Hour(0.22f, 1);
    public static void NoonAutumn() => Hour(0.22f, 4);
    public static void NoonWinter() => Hour(0.22f, 5);
    public static void Dusk() => Hour(0.485f, 2);
    public static void NightAfter() => Hour(0.75f, 3);
    public static void EndHour() { H.Game.Perm.finished = false; H.Sky.SetSeason(H.Game.SeasonNow, true); H.Sky.Follow(); }
    /// <summary>끝난 뒤의 하루를 처음부터 끝까지 흘려 Captures/lapse에 장마다 남긴다. 글과 표는 감춘다.</summary>
    public static string Lapse(string shot, int frames)
    {
        const string to = "Captures/lapse/";
        if (Directory.Exists(to)) Directory.Delete(to, true);
        Directory.CreateDirectory(to);
        H.StartCoroutine(Flow((Shot)Enum.Parse(typeof(Shot), shot), frames, to));
        return "lapse " + frames;
    }

    static IEnumerator Flow(Shot shot, int frames, string to)
    {
        DebugUi.None();
        Hour(0, 1);
        H.Cam.Cut(shot, true);
        U.Root.style.visibility = Visibility.Hidden;
        yield return new WaitForSecondsRealtime(2.5f);
        for (int i = 0; i < frames; i++)
        {
            H.Game.Perm.hour = (float)i / frames;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(to + i.ToString("000") + ".jpg", tex.EncodeToJPG(93));
            UnityEngine.Object.Destroy(tex);
        }
        U.Root.style.visibility = Visibility.Visible;
        H.Cam.Cut(Shot.Play, true);
        File.WriteAllText(to + "done", "ok");
    }

    /// <summary>탁본을 떠서 연다. Keep은 그 장을 Captures/맥놀이에 남긴다.</summary>
    public static void Print() { if (U.Print.style.display == DisplayStyle.None) U.TogglePrint(); }
    public static void Keep() => U.Print.Keep();
    public static void Unprint() { if (U.Print.style.display != DisplayStyle.None) U.Close(); }
    static void Stage(Shot shot) { U.Cinema(true); H.Cam.Cut(shot, true); U.Story.Skippable(true); }
    public static void Line() { Stage(Shot.Title); U.Story.Line("천 년째 밤이다."); }
    public static void DayLine() { U.Story.Skippable(true); U.Story.Line("약속은 지켜졌다."); }
    public static void DayName() { U.Story.HideLines(); U.Story.BigLogo(); }
    public static void Season() { Stage(Shot.Season); U.Story.Season(H.Game.Act.Season); }
    public static void Night() { Stage(Shot.Night); U.Story.Night(13, 1840, 2); }
    public static void Slip() => U.Story.Call(12);
    /// <summary>막에 맞는 비석. 숫자는 뜨는 겹이고, Done을 부르면 다 뜬 모습이 된다.</summary>
    static void Stele(int layer) { Stage(Shot.Pavilion); U.Story.Paint(Mathf.Min(4, H.Game.Perm.act), layer); }
    public static void Stele0() => Stele(0);
    public static void Stele1() => Stele(1);
    public static void Stele2() => Stele(2);
    public static void Stele3() => Stele(3);
    public static void Done() => U.Story.FinishPaint();
    public static void Unsay() { U.Story.Clear_(); U.Cinema(false); H.Cam.Cut(Shot.Play, true); }

    // ─── 악보와 조각배 ───

    static void Song(bool on) { if (U.ScoreOn != on) U.ToggleScore(); }
    public static void Sheet() => Song(true);
    public static void Unsheet() => Song(false);
    /// <summary>열린 줄을 짧은 가락으로 채운다. 높낮이와 악기, 빈 칸이 골고루 들어간다.</summary>
    public static void Tune()
    {
        var g = H.Game;
        int[] tones = { 0, 2, 1, -1, 3, 4, 0, -1, 2, -2, 1, 0 };
        g.Perm.scoreOld = false;
        for (int c = 0; c < g.ScoreColumns * Score.Rows; c++)
        {
            int t = tones[(c + c / Score.Rows * 5) % tones.Length];
            int code = t == -1 ? 0 : t == -2 ? Score.Band(c / Score.Rows % 4) : Score.Note(t, c % 5 == 2 ? 2 : c % 7 == 3 ? 0 : 1);
            if (g.CanWrite(code)) g.Perm.score[c] = code;
        }
    }
    static VisualElement _held;
    /// <summary>악보의 것에 손을 댄 것처럼 쪽지를 띄운다. 뗄 때는 Off를 부른다.</summary>
    static void Hold(object from, string field, int i) { Off(); var v = from.GetType().GetField(field, Any).GetValue(from); _held = v is VisualElement[] a ? a[i] : (VisualElement)v; DebugUi.Send<PointerEnterEvent>(_held); }
    public static void Off() { if (_held != null) DebugUi.Send<PointerLeaveEvent>(_held); _held = null; }
    public static void HoldTone() => Hold(U.Sheet, "_tones", 0);
    public static void HoldBand() => Hold(U.Sheet, "_bands", 0);
    public static void HoldOld() => Hold(U.Sheet, "_old", 0);
    public static void HoldScore() => Hold(U.Hud, "_toolScore", 0);
    static void Found(int mask) { H.Game.Perm.phrases = mask; H.Game.Perm.scoreOld = mask != 0; H.Game.MarkDirty(); }
    public static void SomeSong() => Found(0b10111);
    public static void WholeSong() => Found((1 << Score.Phrases.Length) - 1);
    public static void NoSong() => Found(0);

    /// <summary>조각배를 불러 그 장면에 둔다.</summary>
    static void Row(BoatPhase phase, float age, int step)
    {
        var g = H.Game;
        if (g.Boat.Phase == BoatPhase.Away)
        {
            // 다른 이가 와 있으면 배가 오지 않는다. 오지 않은 배의 때만 옮겨 놓으면 부를 가락이 없어 오류가 난다
            g.Guest = default;
            g.Unwatched = false;
            for (int i = 0; i < 40 && g.Boat.Phase == BoatPhase.Away; i++) { g.Guest = default; Set(g, "_callIn", 0f); g.Tick(0.05); }
            if (g.Boat.Phase == BoatPhase.Away) return;
        }
        g.Boat.Phase = phase;
        g.Boat.Age = age;
        g.Boat.Step = step;
        g.Boat.Heard = phase != BoatPhase.Coming && phase != BoatPhase.Singing;
    }
    public static void BoatComing() => Row(BoatPhase.Coming, 3.6f, 0);
    public static void BoatSinging() => Row(BoatPhase.Singing, H.Game.PhraseNotes > 0 ? H.Game.PhraseTime(0) - 0.3f : 0.3f, 0);
    public static void BoatListening() => Row(BoatPhase.Listening, 0, 2);
    public static void BoatThanks() => Row(BoatPhase.Thanks, 0.2f, 0);
    public static void BoatLeaving() => Row(BoatPhase.Leaving, 2.4f, 0);
    public static void Unboat() => H.Game.Boat = default;

    // ─── 종이 불러 찾아온 이 ───

    static void Pass(float seconds) { H.Game.Unwatched = false; for (float t = 0; t < seconds; t += 0.05f) H.Game.Tick(0.05); }

    /// <summary>그 장면이 될 때까지 흘려보낸다. hand면 놀이도 대신 해 준다.</summary>
    static void Until(Func<Game, bool> done, bool hand)
    {
        var g = H.Game;
        g.Unwatched = false;
        for (int i = 0; i < 3000 && g.GuestHere && !done(g); i++)
        {
            if (hand && i % 4 == 0) Help(g);
            g.Tick(0.05);
        }
    }

    static void Help(Game g)
    {
        switch (g.Guest.Who)
        {
            case GuestId.Sweeper:
                for (int c = Game.SnowColumns - 1; c >= 0; c--)
                    for (int r = 0; r < Game.SnowRows; r++)
                        if (g.Playing(GuestId.Sweeper) && g.Snow(c, r)) { g.SnowAt(c, r, out float sx, out float sy); g.TouchGuest(sx, sy); return; }
                break;
            case GuestId.Planter: if (g.PatAge >= 0 && Math.Abs(g.PatAge - g.PatBeat) < 0.12f) g.TouchGuest(g.Guest.X, g.Guest.Y); break;
            case GuestId.Writer: if (UnityEngine.Random.value < 0.25f) g.Nudge(g.LetterX, g.LetterY - 0.9f * g.BoatScale); break;
            case GuestId.Dog: Throw(g); break;
        }
    }

    static void Throw(Game g)
    {
        for (int i = 0; i < Game.LostThings; i++)
            if (!g.LostFound(i) && g.Dog.Act == Game.DogAct.Sit) { g.LostAt(i, out float x, out float y); g.Nudge(x, y); return; }
    }

    static void Call(GuestId who) { H.Game.Unwatched = false; for (int i = 0; i < 60 && !H.Game.Summon(who); i++) { } }
    static void Meet(GuestId who, float after = 0) { Call(who); Until(g => g.Guest.Phase != GuestPhase.Coming, false); Pass(after); }
    public static void Thanks() => Until(g => g.Guest.Phase == GuestPhase.Thanks, true);
    public static void Second() => Pass(1);
    public static void Leaves() => Until(g => g.Guest.Phase == GuestPhase.Leaving, false);
    public static void Unguest() { Set(H.Game, "_callIn", 60f); H.Game.Guest = default; }
    static void Left(int sweeper, int planter, int writer, int dog) { H.Game.Perm.guests = new[] { sweeper, planter, writer, dog }; H.Game.MarkDirty(); H.Guests.Snap(); }
    public static void Traces() => Left(1, 3, 3, 1);
    /// <summary>찾아온 이의 놀이를 알려 주는 손만 다시 나오게 한다.</summary>
    public static void Untaught() => H.Game.Perm.guide = 0x7FFF;
    public static void NoTraces() => Left(0, 0, 0, 0);

    public static void SweepComes() { Call(GuestId.Sweeper); Pass(1.0f); }
    /// <summary>벗이 반쯤 쓸어 왔고 이쪽에서도 한 줄 쓸었다.</summary>
    public static void Sweep()
    {
        Meet(GuestId.Sweeper, 5);
        var g = H.Game;
        g.TouchGuest(g.Guest.X + g.PathHalf * 0.95f, g.Guest.Y + 0.2f);
        g.DragGuest(g.Guest.X + g.PathHalf * 0.45f, g.Guest.Y - 0.2f);
    }
    public static void PlantComes() { Call(GuestId.Planter); Pass(2.2f); }
    public static void Plant() => Meet(GuestId.Planter, 0.8f);
    public static void PlantHalf() => Until(g => g.Guest.Step >= 3, true);
    public static void WriteComes() { Call(GuestId.Writer); Pass(2.6f); }
    public static void Write() => Meet(GuestId.Writer, 0.5f);
    public static void WriteHalf() => Until(g => g.LetterY > g.Guest.Y, true);
    public static void DogComes() { Call(GuestId.Dog); Pass(1.6f); }
    public static void Dog() => Meet(GuestId.Dog, 1);
    public static void DogSwims() { Throw(H.Game); Pass(1.1f); }
    public static void DogBrings() { Until(g => g.Dog.Act == Game.DogAct.Back, true); Pass(0.4f); }
    public static void DogOne() => Until(g => g.Guest.Step == 1 && g.Dog.Act == Game.DogAct.Sit, true);

    // ─── 움직이는 그림을 한 벽에 ───

    static VisualElement _wall;
    public static void Wall() => Hang(false);
    public static void WallTones() => Hang(true);
    public static void Unwall() { _wall?.RemoveFromHierarchy(); _wall = null; }

    static void Hang(bool tinted)
    {
        Unwall();
        _wall = Maengnori.UI.Ui.Box("fill");
        _wall.style.backgroundColor = Palette.Ground;
        _wall.style.flexDirection = FlexDirection.Row;
        _wall.style.flexWrap = Wrap.Wrap;
        foreach (Maengnori.UI.Scene s in Enum.GetValues(typeof(Maengnori.UI.Scene)))
        {
            var picto = new Maengnori.UI.Picto();
            picto.style.width = 230;
            picto.style.height = 124;
            picto.Set(s, 0, tinted);
            var box = Maengnori.UI.Ui.Box(null, Maengnori.UI.RubExtensions.Rubbed(picto, Maengnori.UI.Rub.Small, 62), Maengnori.UI.Ui.Text(s.ToString()));
            box.style.width = Length.Percent(12.4f);
            box.style.alignItems = Align.Center;
            _wall.Add(box);
        }
        U.Root.Add(_wall);
    }

    // ─── 오래 돌리기 ───

    static readonly string[] Mix = ("Tour.Unsay DebugUi.None DebugState.Act4 DebugState.Early DebugUi.Still DebugUi.Sky DebugUi.Feats DebugUi.Settings Tour.Line Tour.Stele2 Tour.Done Tour.Unsay "
        + "Tour.Night Tour.Pick Tour.Unpick Tour.Away DebugUi.None DebugState.Finale Tour.Slip DebugState.Act2 Tour.Unsay Tour.Title Tour.Untitle Tour.Dawn Tour.Undawn DebugUi.None "
        + "Tour.Sheet Tour.Unsheet Tour.SomeSong Tour.WholeSong Tour.NoSong Tour.BoatSinging Tour.BoatListening Tour.BoatThanks Tour.Unboat DebugState.Act3 "
        + "Tour.SweepComes Tour.Sweep Tour.Thanks Tour.Plant Tour.PlantHalf Tour.Thanks Tour.Leaves Tour.Write Tour.WriteHalf Tour.Thanks Tour.Dog Tour.DogSwims Tour.DogBrings Tour.Thanks Tour.Unguest Tour.Traces Tour.NoTraces "
        + "Tour.Morning Tour.NoonSpring Tour.Dusk Tour.NightAfter Tour.EndHour Tour.Print Tour.Unprint Tour.Print Press.Esc Press.P Press.B Press.D Press.A Press.Four Press.Enter").Split(' ');

    /// <summary>창과 장면을 뒤섞어 여닫으며, 오류가 나면 그때의 걸음과 함께 Captures/look/soak.txt에 적는다.</summary>
    public static string Soak(int rounds)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Dir + "soak.txt", "");
        H.StartCoroutine(Shake(rounds));
        return "soak " + rounds;
    }

    static void Hear(string m, string stack, LogType t)
    {
        if (t == LogType.Error || t == LogType.Exception) File.AppendAllText(Dir + "soak.txt", _step + ": " + m.Substring(0, Mathf.Min(160, m.Length)) + "\n");
    }

    static IEnumerator Shake(int rounds)
    {
        var rnd = new System.Random(7);
        Application.logMessageReceived += Hear;
        for (int i = 0; i < rounds; i++)
        {
            string next = Mix[rnd.Next(Mix.Length)];
            _step = _step.Substring(_step.LastIndexOf('>') + 1) + ">" + next;
            try { Call(next); }
            catch (Exception e) { Hear(e.InnerException?.Message ?? e.Message, "", LogType.Error); }
            yield return new WaitForSecondsRealtime(0.1f + 0.5f * (float)rnd.NextDouble());
        }
        Application.logMessageReceived -= Hear;
        File.AppendAllText(Dir + "soak.txt", "끝 " + rounds + "\n");
        File.WriteAllText(Dir + "done", "ok");
    }
}
