using UnityEngine;
using UnityEngine.InputSystem;
using Maengnori.Core;
using Maengnori.UI;

namespace Maengnori
{
    public enum InputMode { Title, Play, Brush, Still, Story, Screen, After }

    /// <summary>마우스와 키보드를 게임의 명령으로 바꾼다. 누르는 순간 곧바로 두드리고, 붙들면 숨을 모은다.</summary>
    public sealed class LakeInput : MonoBehaviour
    {
        const float HoldAfter = 0.26f, ChargeSeconds = 0.85f, RepeatEvery = 0.24f, StillSeconds = 1.35f;

        GameHost _host;
        GameUi _ui;
        public BrushTool Brush { get; private set; }
        public bool BrushOn { get; private set; }
        public bool StillOn { get; private set; }

        bool _down, _orbiting, _rubs, _off;
        float _held, _repeat, _charge, _still;
        int _koan;
        Vector2 _lake, _aim;

        /// <summary>모으는 중인 숨(0~1). 소리와 화면이 읽는다.</summary>
        public float Charge => _charge;
        /// <summary>고요에 드는 중(0~1).</summary>
        public float StillHold => _still;
        /// <summary>고요의 자리를 누르고 있다.</summary>
        public bool StillHolding => _still > 0;

        public void Init(GameHost host)
        {
            _host = host;
            _ui = host.Ui;
            Brush = new BrushTool(host);
        }

        Game G => _host.Game;

        public InputMode Mode =>
            !_host.Started ? (_ui.AnyScreen ? InputMode.Screen : InputMode.Title)
            : _ui.AnyScreen ? InputMode.Screen
            : _host.Story.Busy ? InputMode.Story
            : StillOn ? InputMode.Still
            : BrushOn ? InputMode.Brush
            : G.Perm.finished ? InputMode.After : InputMode.Play;

        /// <summary>호수를 바로 만지고 있다. 끝을 본 뒤에도 같다.</summary>
        public bool OnLake => Mode == InputMode.Play || Mode == InputMode.After;

        public void ToggleBrush()
        {
            if (BrushOn) { EndBrush(); return; }
            if (!G.BrushUnlocked || !OnLake) return;
            BrushOn = true;
            Brush.Begin();
            _host.Lake.BrushMode = true;
            _host.Cam.Plan = true;
            UiSound.Play?.Invoke("brushUp");
            _ui.BrushBar.Refresh();
        }

        public void EndBrush()
        {
            if (!BrushOn) return;
            BrushOn = false;
            Brush.Cancel();
            _host.Lake.BrushMode = false;
            _host.Cam.Plan = false;
            UiSound.Play?.Invoke("brushDown");
        }

        /// <summary>여운꽃이 필 자리를 고르기 시작한다.</summary>
        public void BeginStill(int koan)
        {
            if (G.ActClearPending) return;
            EndBrush();
            StillOn = true;
            _koan = koan;
            _still = 0;
        }

        public void CancelStill()
        {
            StillOn = false;
            _still = 0;
        }

        public void Drop()
        {
            _down = _rubs = false;
            _charge = 0;
            _held = 0;
        }

        /// <summary>다른 창으로 넘어갔다. 쥐고 있던 것을 모두 놓아, 돌아왔을 때 엉뚱한 획이나 타종이 나가지 않게 한다.</summary>
        void Away(float dt)
        {
            Drop();
            if (Brush.Drawing) Brush.Cancel();
            _orbiting = false;
            _still = 0;
            _host.Sky.Dim = Mathf.MoveTowards(_host.Sky.Dim, _host.Story.Dim, dt * 1.6f);
        }

        public void Tick(float dt)
        {
            var mouse = Mouse.current;
            var lake = _host.Lake;
            lake.CursorOn = false;
            lake.CursorCharge = 0;
            if (!Application.isFocused && !Application.isEditor) { Away(dt); return; }
            Wake();
            Keys(Mode);
            var mode = Mode; // 방금 누른 키가 창이나 붓을 바꿨을 수 있다
            if (mode != InputMode.Still) _host.Sky.Dim = Mathf.MoveTowards(_host.Sky.Dim, _host.Story.Dim, dt * 1.6f);
            if (mouse == null) { Drop(); return; }

            var at = mouse.position.ReadValue();
            bool over = _ui.Blocks(at);
            bool hit = _host.Cam.ScreenToLake(at, out _lake), onLake = hit && _lake.magnitude < G.LakeRadius + 0.8f;
            if (hit && !over) _aim = Vector2.ClampMagnitude(_lake, G.LakeRadius);
            bool press = mouse.leftButton.wasPressedThisFrame && !over, held = mouse.leftButton.isPressed;

            View(mouse, mode, over, dt);
            switch (mode)
            {
                case InputMode.Title:
                    if (press) _host.Begin();
                    break;
                case InputMode.Story:
                    if (press) _host.Story.Skip();
                    break;
                case InputMode.After:
                case InputMode.Play: Play(press, held, over, hit, onLake, dt); break;
                case InputMode.Brush: Draw(press, held, hit, onLake); break;
                case InputMode.Still: Still(press, held, over, onLake, dt); break;
            }
            if (mode != InputMode.Play && mode != InputMode.After) Drop();
        }

        void View(Mouse mouse, InputMode mode, bool over, float dt)
        {
            if (mode == InputMode.Screen || mode == InputMode.Story || mode == InputMode.Title) { _orbiting = false; return; }
            float wheel = mouse.scroll.ReadValue().y;
            if (!over && Mathf.Abs(wheel) > 0.01f) _host.Cam.Zoom(Mathf.Clamp(wheel, -1, 1));
            if (mouse.rightButton.wasPressedThisFrame && !over)
            {
                if (mode == InputMode.Brush && Brush.Drawing) Brush.Cancel();
                else _orbiting = true;
            }
            if (!mouse.rightButton.isPressed) _orbiting = false;
            if (_orbiting) _host.Cam.Orbit(mouse.delta.ReadValue() * (1080f / Mathf.Max(480, Screen.height)));
            if (mouse.middleButton.wasPressedThisFrame && !over) _host.Cam.ResetView();
        }

        void Play(bool press, bool held, bool over, bool hit, bool onLake, float dt)
        {
            var lake = _host.Lake;
            bool can = G.CanTap;
            if (!over && onLake)
            {
                lake.CursorOn = can;
                lake.Cursor = _lake;
                lake.CursorRadius = G.TapRadius;
                bool path = G.Layout.StrokeCount > 0 && G.Sim.Nearest(_lake.x, _lake.y, G.TapRadius, onPathOnly: true) >= 0;
                lake.CursorColor = Palette.Lin(path ? Palette.Gold : Palette.Paper);
                Hand(lake);
            }
            if (press && hit && Boat()) return;
            if (press && hit && G.TouchGuest(_lake.x, _lake.y)) { _rubs = true; _off = false; }
            if (_rubs)
            {
                // 손님을 만지던 손은 뗄 때까지 물을 두드리지 않는다
                if (!held) _rubs = false;
                else if (G.Playing(GuestId.Sweeper))
                {
                    // 상점 위나 물 밖으로 나갔던 손은 돌아온 자리부터 다시 쓴다
                    if (!onLake || over) _off = true;
                    else if (!_off) G.DragGuest(_lake.x, _lake.y);
                    else if (G.TouchGuest(_lake.x, _lake.y)) _off = false;
                }
                return;
            }
            if (press && onLake)
            {
                if (!can && G.Nudge(_lake.x, _lake.y))
                {
                    lake.AddRing(_lake, 0.2f, 1.4f * G.BoatScale, 0.7f, 0.05f, 0.4f, Palette.Lin(Palette.Mark) * 0.8f);
                    return;
                }
                if (!can)
                {
                    UiSound.Deny();
                    if (G.Koan == KoanId.NonAction) _ui.Floats.Pop(new Vector3(_lake.x, 0.3f, _lake.y), Words.NoTap, 22, 1.2f, "hand");
                    return;
                }
                G.Tap(_lake.x, _lake.y);
                _down = true;
                _held = _charge = 0;
                _repeat = RepeatEvery;
            }
            if (!_down) return;
            if (!held)
            {
                // 물가를 조금 벗어나 놓아도 모은 숨을 버리지 않는다. 상점 위에서 놓으면 거둔다
                if (_charge > 0.12f && !over) G.Heavy(_aim.x, _aim.y, _charge);
                Drop();
                return;
            }
            _held += dt;
            if (_held < HoldAfter) return;
            if (G.HeavyUnlocked && G.Run.breath >= 1)
            {
                _charge = Mathf.Min(1, _charge + dt / ChargeSeconds);
                lake.CursorOn = !over;
                lake.Cursor = _aim;
                lake.CursorRadius = G.TapRadius;
                lake.CursorCharge = _charge;
                return;
            }
            // 숨이 차기 전이거나 아직 모아 치기를 모르면, 붙들고 있는 동안 이어서 두드린다
            _charge = 0;
            _repeat -= dt;
            if (_repeat > 0) return;
            // 물 밖에 나가 있던 동안의 몫을 돌아와서 한꺼번에 두드리지 않는다
            if (!onLake || over) { _repeat = 0; return; }
            _repeat += RepeatEvery;
            G.Tap(_lake.x, _lake.y);
        }

        /// <summary>손님의 자리에서는 손끝의 고리가 그 놀이에 맞게 바뀐다.</summary>
        void Hand(LakeView lake)
        {
            if (G.Guest.Phase != GuestPhase.Playing) return;
            float s = G.BoatScale;
            switch (G.Guest.Who)
            {
                case GuestId.Writer:
                case GuestId.Dog: lake.CursorOn = true; return;
                case GuestId.Planter when (_lake - new Vector2(G.Guest.X, G.Guest.Y)).magnitude < G.RimRadius + 0.45f * s: lake.CursorRadius = 0.30f * s; break;
                case GuestId.Sweeper when G.OnPath(_lake.x, _lake.y): lake.CursorRadius = 0.62f * s; break;
                default: return;
            }
            lake.CursorOn = true;
            lake.CursorColor = Palette.Lin(Palette.Mark);
        }

        /// <summary>조각배와 그 앞의 꽃을 눌렀는가. 앉은 사람은 물 위로 솟아 있어 그 높이에서도 살핀다.</summary>
        bool Boat()
        {
            if (!G.BoatSings) return false;
            if (G.TouchBoat(_lake.x, _lake.y)) return true;
            var ray = _host.Cam.Main.ScreenPointToRay(Mouse.current.position.ReadValue());
            float high = 0.55f * G.BoatScale;
            var p = ray.origin + ray.direction * ((high - ray.origin.y) / ray.direction.y);
            var off = new Vector2(p.x - G.Boat.X, p.z - G.Boat.Y);
            return off.magnitude < 0.75f * G.BoatScale && G.TouchBoat(G.Boat.X, G.Boat.Y);
        }

        void Draw(bool press, bool held, bool hit, bool onLake)
        {
            var lake = _host.Lake;
            if (onLake)
            {
                lake.CursorOn = true;
                lake.Cursor = _lake;
                lake.CursorRadius = 0.28f;
                lake.CursorColor = Palette.Lin(Palette.Gold) * 1.4f;
            }
            if (press && onLake)
            {
                Brush.Down(_lake);
                UiSound.Play?.Invoke("brush");
            }
            else if (!held)
            {
                if (Brush.Drawing && Brush.Up() && Brush.Looped) UiSound.Play?.Invoke("loop");
            }
            else if (hit) Brush.Move(_lake); // 수평선 위를 가리키는 동안에는 붓이 멈춘다
        }

        void Still(bool press, bool held, bool over, bool onLake, float dt)
        {
            var lake = _host.Lake;
            if (onLake && !over)
            {
                lake.CursorOn = true;
                lake.Cursor = _lake;
                lake.CursorRadius = Mathf.Lerp(1.3f, 0.5f, _still);
                lake.CursorColor = Palette.Lin(Palette.Tones[5]) * 1.6f;
                lake.CursorCharge = _still;
            }
            bool on = held && onLake && !over;
            _still = on ? _still + dt / StillSeconds : Mathf.Max(0, _still - dt * 1.5f);
            _host.Sky.Dim = Mathf.SmoothStep(0, 1, _still);
            if (_still < 1) return;
            StillOn = false;
            _still = 0;
            _host.Story.PlayStill(_lake.x, _lake.y, _koan);
        }

        /// <summary>
        /// 창이 뒤로 가면 입력 장치는 잠시 꺼졌다가 앞으로 올 때 켜진다. 그 사이 초점 설정이 바뀌면
        /// 자판만 꺼진 채 남아 모든 키가 먹지 않으므로, 앞에 있는데 꺼져 있으면 다시 켠다.
        /// </summary>
        static void Wake()
        {
            if (Application.isEditor) return;
            var kb = Keyboard.current;
            if (kb != null && !kb.enabled) InputSystem.EnableDevice(kb);
        }

        void Keys(InputMode mode)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Back(mode); return; }
            bool space = kb.spaceKey.wasPressedThisFrame, enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            if (mode == InputMode.Title) { if (space || enter) _host.Begin(); return; }
            if (mode == InputMode.Story) { if (space || enter) _host.Story.Skip(); return; }
            if (mode == InputMode.Still) return;
            if ((space || enter) && _ui.Showing(_ui.Offline)) { _ui.Dismiss(); return; }
            bool after = G.Perm.finished;
            if (enter && _ui.Print.Shown() && mode == InputMode.Screen) { _ui.Print.Keep(); return; }
            // 끝맺음에서 연 창에서는 다른 창으로 새지 않는다
            if (after && mode == InputMode.Screen && !_ui.Feats.Shown() && !_ui.Print.Shown()) return;
            if (kb.sKey.wasPressedThisFrame && G.StarsUnlocked && !after) _ui.Toggle(_ui.Sky);
            else if (kb.qKey.wasPressedThisFrame && G.StillUnlocked && !after) _ui.Toggle(_ui.Still);
            else if (kb.aKey.wasPressedThisFrame) _ui.Toggle(_ui.Feats);
            else if (kb.dKey.wasPressedThisFrame) _ui.ToggleScore();
            else if (kb.pKey.wasPressedThisFrame) _ui.TogglePrint();
            mode = Mode; // 방금 창을 열었으면 함께 눌린 다른 키는 버린다
            if (mode == InputMode.Screen) return;
            if (kb.bKey.wasPressedThisFrame) ToggleBrush();
            if (mode == InputMode.Brush)
            {
                if (!kb.zKey.wasPressedThisFrame) return;
                if (Brush.Drawing) Brush.Cancel();
                else if (Brush.CanUndo) Brush.Undo();
                else return;
                UiSound.Click();
                return;
            }
            if (after)
            {
                for (int i = 0; i < 4; i++) if (kb[Key.Digit1 + i].wasPressedThisFrame) _ui.Hud.Play(i);
                return;
            }
            if (space && G.PulseUnlocked && !G.ReleasePulse()) UiSound.Deny();
            if (enter && G.InFinale && !G.RingBell()) UiSound.Deny();
            if (kb.digit1Key.wasPressedThisFrame) _ui.Hud.Play(0);
            if (kb.digit2Key.wasPressedThisFrame) _ui.Hud.Play(1);
            if (kb.digit3Key.wasPressedThisFrame) _ui.Hud.Play(2);
            if (kb.digit4Key.wasPressedThisFrame) _ui.Hud.Play(3);
        }

        void Back(InputMode mode)
        {
            switch (mode)
            {
                case InputMode.Screen: _ui.Dismiss(); break;
                case InputMode.Story: _host.Story.Skip(); break;
                case InputMode.Still: CancelStill(); break;
                case InputMode.Brush: EndBrush(); break;
                default:
                    if (mode == InputMode.Title) _ui.Open(_ui.Settings);
                    else if (_ui.ScoreOn) _ui.ToggleScore();
                    else if (G.Perm.finished) _ui.Open(_ui.Ending);
                    else _ui.Open(_ui.Settings);
                    break;
            }
        }
    }
}
