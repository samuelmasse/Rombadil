using AlvorKit;

namespace Rombadil;

[TestClass]
public class RombadilControlsTest
{
    [TestMethod]
    public void PlayersRouteIndependentlyAndSocdNeutralCancelsOpposites()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new RombadilControls(actions);

        NesButtons p1 = 0;
        NesButtons p2 = 0;
        var resetHit = false;
        loop.Update += dt =>
        {
            actions.Update(dt);
            p1 = controls.ReadPlayer1();
            p2 = controls.ReadPlayer2();
            resetHit |= controls.Reset.WasPressed;
        };

        // Player 1 keyboard A + Right while Player 2 uses controller 2 B + Up (both pads connected).
        host.RaiseKeyDown(Keys.S);
        host.RaiseKeyDown(Keys.Right);
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0f, 0f);
        host.Gamepads[1] = new(GamepadButtons.X | GamepadButtons.DPadUp, default, default, 0f, 0f);
        host.RaiseUpdate();

        Assert.AreEqual(NesButtons.A | NesButtons.Right, p1);
        Assert.AreEqual(NesButtons.B | NesButtons.Up, p2);
        Assert.IsFalse(resetHit);

        // Opposite directions on D-Pad cancel out (SOCD neutral).
        host.RaiseKeyDown(Keys.Left);
        host.RaiseUpdate();
        Assert.AreEqual(NesButtons.A, p1);
        host.RaiseKeyUp(Keys.Left);
        host.RaiseKeyUp(Keys.Right);
        host.RaiseKeyUp(Keys.S);
        host.Gamepads[1] = null;

        // Ctrl+R resets console without triggering Player 2 Start (plain R).
        host.RaiseKeyDown(Keys.LeftControl);
        host.RaiseKeyDown(Keys.R);
        host.RaiseUpdate();

        Assert.IsTrue(resetHit);
        Assert.AreEqual((NesButtons)0, p2);
    }

    [TestMethod]
    public void ControlsTomlExportsBothPlayersAndEmulatorSections()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        _ = new RombadilControls(actions);

        var toml = InputConfigStore.Serialize(actions.ExportDocument());

        StringAssert.Contains(toml, "[Players]");
        StringAssert.Contains(toml, "Player1 = \"KeyboardAndGamepad1\"");
        StringAssert.Contains(toml, "Player2 = \"KeyboardAndGamepad2\"");
        StringAssert.Contains(toml, "[Actions.Emulator]");
        StringAssert.Contains(toml, "[Actions.Player1]");
        StringAssert.Contains(toml, "[Actions.Player2]");
        StringAssert.Contains(toml, "Reset = [\"Ctrl+Key.R\"]");

        var diagnostics = new List<InputConfigDiagnostic>();
        Assert.IsTrue(InputConfigStore.TryParse(toml, diagnostics, out _));
        Assert.AreEqual(0, diagnostics.Count);
    }

    private class FakeWindowHost : IWindowHost
    {
        public event Action? Closing { add { } remove { } }
        public event Action<WindowFrameEvent>? UpdateFrame;
        public event Action<WindowFrameEvent>? RenderFrame { add { } remove { } }
        public event Action<WindowMouseButtonEvent>? MouseDown { add { } remove { } }
        public event Action<WindowMouseButtonEvent>? MouseUp { add { } remove { } }
        public event Action<WindowMouseWheelEvent>? MouseWheel { add { } remove { } }
        public event Action<WindowMouseMoveEvent>? MouseMove { add { } remove { } }
        public event Action<WindowKeyEvent>? KeyDown;
        public event Action<WindowKeyEvent>? KeyUp;
        public event Action<WindowPositionEvent>? Move { add { } remove { } }
        public event Action<WindowResizeEvent>? Resize { add { } remove { } }
        public event Action<WindowTextInputEvent>? TextInput { add { } remove { } }
        public event Action<bool>? FocusChanged { add { } remove { } }
        public event Action<int, bool>? GamepadConnectionChanged { add { } remove { } }

        public bool IsExiting { get; set; }
        public bool IsFocused { get; set; } = true;
        public bool IsFullscreen { get; set; }
        public bool IsVisible { get; set; } = true;
        public Vec2u ClientSize { get; set; } = new(1280u, 720u);
        public Vec2u MonitorSize { get; set; } = new(1920u, 1080u);
        public float MonitorScale { get; set; } = 1f;
        public int MonitorIndex { get; set; }
        public Vec2 MousePosition { get; set; }
        public WindowState WindowState { get; set; }
        public CursorMode CursorMode { get; set; }
        public CursorShape CursorShape { get; set; }
        public VSyncMode VSyncMode { get; set; }
        public int MaxFps { get; set; }
        public int BackgroundMaxFps { get; set; } = 30;
        public string Title { get; set; } = string.Empty;
        public string Clipboard { get; set; } = string.Empty;
        public GamepadState?[] Gamepads { get; } = new GamepadState?[16];

        public void GetMonitors(List<MonitorInfo> destination) => destination.Clear();
        public void Close() => IsExiting = true;
        public void SwapBuffers() { }
        public void Run() { }
        public void SetIcon(Vec2u size, ReadOnlySpan<Vec4u8> pixels) { }
        public void SetIcons(ReadOnlySpan<WindowIconImage> images) { }
        public bool UpdateGamepadMappings(string mappings) => true;

        public bool TryGetGamepad(int index, out GamepadState state)
        {
            state = Gamepads[index] ?? default;
            return Gamepads[index].HasValue;
        }

        public bool TryGetGamepadInfo(int index, out GamepadInfo info)
        {
            var connected = Gamepads[index].HasValue;
            info = new(index, connected, connected, connected ? $"Pad {index + 1}" : string.Empty, string.Empty, GamepadGlyphStyle.Xbox);
            return connected;
        }

        public bool TryGetRawJoystick(
            int index, Span<float> axes, out int axisCount, Span<byte> buttons, out int buttonCount, Span<byte> hats, out int hatCount)
        {
            axisCount = buttonCount = hatCount = 0;
            return false;
        }

        public bool TryGetKeyName(Keys key, Span<char> destination, out int written)
        {
            written = 0;
            return false;
        }

        public void RaiseKeyDown(Keys key) => KeyDown?.Invoke(new(key, false));
        public void RaiseKeyUp(Keys key) => KeyUp?.Invoke(new(key, false));
        public void RaiseUpdate() => UpdateFrame?.Invoke(new(0.016, 0.016));
    }
}
