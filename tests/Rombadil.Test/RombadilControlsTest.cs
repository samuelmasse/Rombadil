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
        var controls = new RombadilControls(actions, new(actions));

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
        _ = new RombadilControls(actions, new(actions));

        var toml = InputConfigStore.Serialize(actions.ExportDocument());

        StringAssert.Contains(toml, "[Players]");
        StringAssert.Contains(toml, "Player1 = \"KeyboardAndGamepad1\"");
        StringAssert.Contains(toml, "Player2 = \"KeyboardAndGamepad2\"");
        StringAssert.Contains(toml, "[Actions.BridgeTrigger]");
        StringAssert.Contains(toml, "Bridge = [\"Pad.LT\"]");
        StringAssert.Contains(toml, "[Actions.Emulator]");
        StringAssert.Contains(toml, "[Actions.Player1]");
        StringAssert.Contains(toml, "[Actions.Player2]");
        StringAssert.Contains(toml, "Reset = [\"Ctrl+Key.R\"]");
        StringAssert.Contains(toml, "QuickSave = [\"Key.F5\", \"Pad.RB\"]");
        StringAssert.Contains(toml, "QuickLoad = [\"Key.F9\", \"Pad.LB\"]");
        StringAssert.Contains(toml, "Mute = [\"Key.M\", \"Pad.R3\"]");
        StringAssert.Contains(toml, "Pad.LeftStickLeft");
        StringAssert.Contains(toml, "Pad.LeftStickRight");
        StringAssert.Contains(toml, "Pad.LeftStickDown");
        StringAssert.Contains(toml, "Pad.LeftStickUp");

        var diagnostics = new List<InputConfigDiagnostic>();
        Assert.IsTrue(InputConfigStore.TryParse(toml, diagnostics, out _));
        Assert.AreEqual(0, diagnostics.Count);
    }

    [TestMethod]
    public void RebindCollectsPlayerControlsInOrderWithoutUiClutterAndRebindsCleanly()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new RombadilControls(actions, new(actions));
        var pollResult = 0;
        loop.Update += dt =>
        {
            actions.Update(dt);
            pollResult = controls.PollRebind();
        };

        var rows = new List<RombadilControlRebindRow>();
        controls.CollectRebindRows(rows);

        Assert.IsTrue(rows.Count > 10);
        Assert.AreEqual("Player 1", rows[0].Category);
        Assert.AreEqual("D-Pad Up", rows[0].DisplayName);
        Assert.IsFalse(rows.Any(r => r.Category == "Ui"));
        var firstEmulatorRow = rows.First(r => r.Category == "Emulator");
        Assert.AreEqual("Control Bridge (Hold)", firstEmulatorRow.DisplayName);

        var aRow = rows.First(r => r.Category == "Player 1" && r.DisplayName == "A Button");
        var slots = new List<RombadilControlBindingSlot>();
        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual(2, slots.Count);
        Assert.IsFalse(slots[0].IsGamepad);
        Assert.IsTrue(slots[1].IsGamepad);
        StringAssert.StartsWith(slots[1].Label, "Pad ");

        // Rebind Player 1 A slot 0 from S to Z.
        controls.BeginRebind(aRow.ActionId, aRow.CompositeStep, 0);
        Assert.IsTrue(controls.IsCapturingRebind);
        host.RaiseUpdate();
        Assert.AreEqual(0, pollResult);

        host.RaiseKeyDown(Keys.Z);
        host.RaiseUpdate();
        Assert.AreEqual(1, pollResult);
        Assert.IsFalse(controls.IsCapturingRebind);

        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual("Z", slots[0].Label);

        // Removing slot 0 leaves gamepad binding intact.
        controls.ClearBinding(aRow.ActionId, aRow.CompositeStep, 0);
        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual(1, slots.Count);
        Assert.IsTrue(slots[0].IsGamepad);
    }

    [TestMethod]
    public void ContextualBridgeGatesAllGamepadShortcutsAndFollowsBridgeRebind()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new RombadilControls(actions, new(actions));
        var fullscreen = actions.DefineDigital(
            EngineShortcutsScript.ContextName,
            EngineShortcutsScript.ToggleFullscreenName,
            "Toggle Fullscreen",
            "System",
            InputPlayerRouting.AnyPlayer,
            InputActionOptions.DefaultDigital,
            InputBinding.Key(Keys.F11),
            InputBinding.Gamepad(GamepadButtons.Y));

        InputContextLease bridgeLease = default;
        var pauseHit = false;
        var bridgeDown = false;
        var saveHit = false;
        var loadHit = false;
        var ffHit = false;
        var muteHit = false;
        var fsHit = false;
        var volStep = 0;
        var speedStep = 0;
        NesButtons p1 = 0;

        loop.Update += dt =>
        {
            actions.Update(dt);
            bridgeDown = controls.Bridge.IsDown;
            pauseHit = controls.Pause.WasPressed;
            saveHit = controls.QuickSave.WasPressed;
            loadHit = controls.QuickLoad.WasPressed;
            ffHit = controls.FastForward.WasPressed;
            muteHit = controls.Mute.WasPressed;
            fsHit = fullscreen.WasPressed;
            volStep = controls.Volume.DigitalStep;
            speedStep = controls.Speed.DigitalStep;
            p1 = controls.ReadPlayer1();

            if (bridgeDown && !bridgeLease.IsActive)
            {
                bridgeLease = controls.BridgeContext.Acquire();
                controls.SetGameplayContextsEnabled(false);
            }
            else if (!bridgeDown && bridgeLease.IsActive)
            {
                bridgeLease.Dispose();
                controls.SetGameplayContextsEnabled(true);
            }
        };

        // Without holding Bridge: bare Y, RB, RT, Start, and Left Stick NEVER trigger shortcuts, while Start/Stick reach Player 1.
        host.Gamepads[0] = new(GamepadButtons.Y | GamepadButtons.RightBumper | GamepadButtons.Start, (0.9f, 0f), default, 0f, 0.9f);
        host.RaiseUpdate();
        Assert.IsFalse(bridgeDown);
        Assert.IsFalse(fsHit);
        Assert.IsFalse(saveHit);
        Assert.IsFalse(ffHit);
        Assert.IsFalse(pauseHit);
        Assert.AreEqual(0, speedStep);
        Assert.AreEqual(NesButtons.Start | NesButtons.Right, p1);

        // Keyboard F11 works directly without holding Bridge.
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0f, 0f);
        host.RaiseKeyDown(Keys.F11);
        host.RaiseUpdate();
        host.RaiseKeyUp(Keys.F11);
        Assert.IsTrue(fsHit);

        // Hold Bridge (LT): next frame BridgeContext is active, gameplay contexts disabled, bare pad shortcuts fire cleanly!
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(bridgeDown);

        host.Gamepads[0] = new(GamepadButtons.Y | GamepadButtons.RightBumper | GamepadButtons.Start, default, default, 0.9f, 0.9f);
        host.RaiseUpdate();
        Assert.IsTrue(fsHit);
        Assert.IsTrue(saveHit);
        Assert.IsTrue(ffHit);
        Assert.IsTrue(pauseHit);
        Assert.AreEqual((NesButtons)0, p1);

        // D-Pad under Bridge does NOT trigger Speed, Volume, or Player 1 gameplay.
        host.Gamepads[0] = new(GamepadButtons.DPadUp | GamepadButtons.DPadRight, default, default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.AreEqual(0, volStep);
        Assert.AreEqual(0, speedStep);
        Assert.AreEqual((NesButtons)0, p1);

        // Left Stick under Bridge adjusts Volume (Up/Down) and Speed (Left/Right) alongside LB/RS.
        host.Gamepads[0] = new(GamepadButtons.LeftBumper | GamepadButtons.RightThumb, (0.9f, -0.9f), default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(loadHit);
        Assert.IsTrue(muteHit);
        Assert.AreEqual(1, volStep);
        Assert.AreEqual(1, speedStep);
        Assert.AreEqual((NesButtons)0, p1);

        host.Gamepads[0] = new(GamepadButtons.None, (-0.9f, 0.9f), default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.AreEqual(-1, volStep);
        Assert.AreEqual(-1, speedStep);

        // Release Bridge -> returns cleanly to normal gameplay.
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0f, 0f);
        host.RaiseUpdate();
        Assert.IsFalse(bridgeDown);

        // Rebind Bridge from LT to LB -> LB now gates Bridge shortcuts (and clears LB from QuickLoad), while LT no longer opens Bridge!
        controls.BeginRebind(controls.Bridge.Id, -1, 0);
        loop.Update += _ => controls.PollRebind();
        host.RaiseUpdate();
        host.Gamepads[0] = new(GamepadButtons.LeftBumper, default, default, 0f, 0f);
        host.RaiseUpdate();
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0f, 0f);
        host.RaiseUpdate();

        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.IsFalse(bridgeDown);

        host.Gamepads[0] = new(GamepadButtons.LeftBumper, default, default, 0f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(bridgeDown);
        Assert.IsFalse(loadHit);
        host.Gamepads[0] = new(GamepadButtons.LeftBumper | GamepadButtons.Y, default, default, 0f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(fsHit);
        bridgeLease.Dispose();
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
        public event Action<WindowFileDropEvent>? FilesDropped { add { } remove { } }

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
