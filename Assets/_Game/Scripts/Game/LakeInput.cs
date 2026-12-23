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

        bool _down, _orbiting;
        float _held, _repeat, _charge, _still;
        int _koan;
        Vector2 _lake;

        /// <summary>모으는 중인 숨(0~1). 소리와 화면이 읽는다.</summary>
        public float Charge => _charge;
        /// <summary>고요에 드는 중(0~1).</summary>
        public float StillHold => _still;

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
            : G.Perm.finished ? InputMode.After
            : StillOn ? InputMode.Still
            : BrushOn ? InputMode.Brush : InputMode.Play;

        public void ToggleBrush()
        {
            if (BrushOn) { EndBrush(); return; }
            if (!G.BrushUnlocked || Mode != InputMode.Play) return;
            BrushOn = true;
            Brush.Begin();
            _host.Lake.BrushMode = true;
            _host.Cam.Plan = true;
            UiSound.Open();
            _ui.BrushBar.Refresh();
        }

        public void EndBrush()
        {
            if (!BrushOn) return;
            BrushOn = false;
            Brush.Cancel();
            _host.Lake.BrushMode = false;
            _host.Cam.Plan = false;
            UiSound.Close();
        }

        /// <summary>여운꽃이 필 자리를 고르기 시작한다.</summary>
        public void BeginStill(int koan)
        {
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
            _down = false;
            _charge = 0;
            _held = 0;
        }

        public void Tick(float dt)
        {
            var mouse = Mouse.current;
            var mode = Mode;
            Keys(mode);
            var lake = _host.Lake;
            lake.CursorOn = false;
            lake.CursorCharge = 0;
            if (mode != InputMode.Still) _host.Sky.Dim = Mathf.MoveTowards(_host.Sky.Dim, _host.Story.Dim, dt * 1.6f);
            if (mouse == null || !Application.isFocused && !Application.isEditor) { Drop(); return; }

            var at = mouse.position.ReadValue();
            bool over = _ui.Blocks(at);
            bool onLake = _host.Cam.ScreenToLake(at, out _lake) && _lake.magnitude < G.LakeRadius + 0.8f;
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
                    if (press) _ui.Open(_ui.Ending);
                    break;
                case InputMode.Play: Play(press, held, over, onLake, dt); break;
                case InputMode.Brush: Draw(press, held, onLake); break;
                case InputMode.Still: Still(press, held, over, onLake, dt); break;
            }
            if (mode != InputMode.Play) Drop();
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

        void Play(bool press, bool held, bool over, bool onLake, float dt)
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
            }
            if (press && onLake)
            {
                if (!can)
                {
                    UiSound.Deny();
                    if (G.Koan == KoanId.NonAction) _ui.Floats.Pop(new Vector3(_lake.x, 0.3f, _lake.y), "무위", Palette.Paper);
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
                if (_charge > 0.12f && onLake) G.Heavy(_lake.x, _lake.y, _charge);
                Drop();
                return;
            }
            _held += dt;
            if (_held < HoldAfter) return;
            if (G.HeavyUnlocked && G.Run.breath >= 1)
            {
                _charge = Mathf.Min(1, _charge + dt / ChargeSeconds);
                lake.CursorCharge = _charge;
                return;
            }
            // 숨이 차기 전이거나 아직 모아 치기를 모르면, 붙들고 있는 동안 이어서 두드린다
            _charge = 0;
            _repeat -= dt;
            if (_repeat > 0 || !onLake || over) return;
            _repeat += RepeatEvery;
            G.Tap(_lake.x, _lake.y);
        }

        void Draw(bool press, bool held, bool onLake)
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
            else if (held) Brush.Move(_lake);
            else if (Brush.Drawing) Brush.Up();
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

        void Keys(InputMode mode)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Back(mode); return; }
            bool space = kb.spaceKey.wasPressedThisFrame, enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            if (mode == InputMode.Title) { if (space || enter) _host.Begin(); return; }
            if (mode == InputMode.Story) { if (space || enter) _host.Story.Skip(); return; }
            if (mode == InputMode.After || mode == InputMode.Still) return;
            if (kb.sKey.wasPressedThisFrame && G.StarsUnlocked) _ui.Toggle(_ui.Sky);
            else if (kb.qKey.wasPressedThisFrame && G.StillUnlocked) _ui.Toggle(_ui.Still);
            else if (kb.aKey.wasPressedThisFrame) _ui.Toggle(_ui.Feats);
            if (mode == InputMode.Screen) return;
            if (kb.bKey.wasPressedThisFrame) ToggleBrush();
            if (mode == InputMode.Brush)
            {
                if (kb.zKey.wasPressedThisFrame) { Brush.Undo(); UiSound.Click(); }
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
                case InputMode.After: _ui.Open(_ui.Ending); break;
                default: _ui.Open(_ui.Settings); break;
            }
        }
    }
}
