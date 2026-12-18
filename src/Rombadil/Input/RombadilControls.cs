namespace Rombadil;

/// <summary>Registers 2-player NES controller and emulator actions onto <see cref="RootInputActions"/>.</summary>
[Root]
public partial class RombadilControls
{
    private const float StickThreshold = 0.4f;
    private const int AnyPlayer = InputPlayerRouting.AnyPlayer;

    private readonly RootInputActions actions;
    private readonly RootInputPrompts prompts;
    private readonly InputRebindCapture capture;
    private readonly InputContext pauseMenuContext;
    private readonly InputContext bridgeContext;
    private readonly InputContext player1Context;
    private readonly InputContext player2Context;
    private readonly EmulatorHandles emulator;
    private readonly PadHandles player1;
    private readonly PadHandles player2;
    private RebindState rebind;

    public InputContext PauseMenuContext => pauseMenuContext;
    public InputContext BridgeContext => bridgeContext;
    public DigitalAction Bridge => emulator.Bridge;
    public DigitalAction Pause => emulator.Pause;
    public DigitalAction FastForward => emulator.FastForward;
    public DigitalAction Reset => emulator.Reset;
    public DigitalAction QuickSave => emulator.QuickSave;
    public DigitalAction QuickLoad => emulator.QuickLoad;
    public DigitalAction Mute => emulator.Mute;
    public AxisAction Speed => emulator.Speed;
    public AxisAction Volume => emulator.Volume;

    public long Revision => actions.Revision;
    public int DefinitionCount => actions.Definitions.Count;
    public bool IsCapturingRebind => capture.IsCapturing;
    public InputActionId CapturingAction => rebind.ActionId;
    public int CapturingStep => rebind.CompositeStep;
    public int CapturingBindingIndex => rebind.BindingIndex;
    public string RebindPreview => capture.LivePreview;

    public RombadilControls(RootInputActions actions, RootInputPrompts prompts)
    {
        this.actions = actions;
        this.prompts = prompts;
        capture = new(actions, prompts);
        rebind.CompositeStep = -1;
        rebind.BindingIndex = -1;

        actions.SetPlayerRouting(0, InputPlayerRouting.KeyboardAndGamepad(0));
        actions.SetPlayerRouting(1, InputPlayerRouting.KeyboardAndGamepad(1));

        pauseMenuContext = actions.DefineContext("PauseMenu", InputPriority.PauseMenu, InputBlockPolicy.BlockAll, false);
        bridgeContext = actions.DefineContext("Bridge", InputPriority.CommandBar, InputBlockPolicy.PassThrough, false);
        actions.DefineContext("BridgeTrigger", InputPriority.CommandBar + 10, InputBlockPolicy.PassThrough, true);
        var emulatorContext = actions.DefineContext("Emulator", InputPriority.CommandBar + 5, InputBlockPolicy.PassThrough, true);
        emulatorContext.SetGamepadGate(bridgeContext);
        var engineContext = actions.DefineContext(
            EngineShortcutsScript.ContextName, InputPriority.Engine, InputBlockPolicy.PassThrough, true);
        engineContext.SetGamepadGate(bridgeContext);
        player1Context = actions.DefineContext("Player1", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);
        player2Context = actions.DefineContext("Player2", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);

        var exact = InputActionOptions.DefaultDigital;
        var hold = InputActionOptions.DefaultHold;
        var exactAxis = InputActionOptions.DefaultAxis with { ModifierMatch = InputModifierMatch.Exact };

        emulator = new()
        {
            Bridge = actions.DefineDigital("BridgeTrigger", "Bridge", "Control Bridge (Hold)", "Emulator", AnyPlayer, hold,
                InputBinding.GamepadAxis(GamepadAxis.LeftTrigger)),
            Pause = actions.DefineDigital("Emulator", "Pause", "Pause / Menu", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.Escape),
                InputBinding.Gamepad(GamepadButtons.Start)),
            FastForward = actions.DefineDigital("Emulator", "FastForward", "Fast-Forward", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.P),
                InputBinding.GamepadAxis(GamepadAxis.RightTrigger)),
            QuickSave = actions.DefineDigital("Emulator", "QuickSave", "Quick Save", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.F5),
                InputBinding.Gamepad(GamepadButtons.RightBumper)),
            QuickLoad = actions.DefineDigital("Emulator", "QuickLoad", "Quick Load", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.F9),
                InputBinding.Gamepad(GamepadButtons.LeftBumper)),
            Mute = actions.DefineDigital("Emulator", "Mute", "Mute Audio", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.M),
                InputBinding.Gamepad(GamepadButtons.RightThumb)),
            Speed = actions.DefineAxis("Emulator", "Speed", "Speed", "Emulator", AnyPlayer, exactAxis,
                InputBinding.Axis(Keys.LeftBracket, Keys.RightBracket),
                InputBinding.Axis(
                    InputStep.GamepadAxisNegative(GamepadAxis.LeftX),
                    InputStep.GamepadAxisPositive(GamepadAxis.LeftX)))
                .WithLabels("slower", "faster"),
            Volume = actions.DefineAxis("Emulator", "Volume", "Volume", "Emulator", AnyPlayer, exactAxis,
                InputBinding.Axis(Keys.Minus, Keys.Equal),
                InputBinding.Axis(
                    InputStep.GamepadAxisPositive(GamepadAxis.LeftY),
                    InputStep.GamepadAxisNegative(GamepadAxis.LeftY)))
                .WithLabels("down", "up"),
            Reset = actions.DefineDigital("Emulator", "Reset", "Reset Console", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.R, InputModifierMask.Control)),
        };

        player1 = DefinePad(actions, "Player1", "Player 1", 0,
            Keys.S, Keys.A, Keys.W, Keys.Q, InputBinding.Arrows());
        player2 = DefinePad(actions, "Player2", "Player 2", 1,
            Keys.F, Keys.D, Keys.R, Keys.E, InputBinding.Vec2(Keys.U, Keys.J, Keys.H, Keys.K));
    }

    public static EngineShortcutsSetup CreateEngineShortcutsSetup() => new(new()
    {
        FullscreenBindings =
        [
            InputBinding.Key(Keys.F11),
            InputBinding.Gamepad(GamepadButtons.Y),
        ],
        VSyncBindings = [InputBinding.Key(Keys.F12)],
    });

    public static PerfOverlaySetup CreatePerfOverlaySetup() => new(new()
    {
        CycleBindings =
        [
            InputBinding.Key(Keys.F3),
            InputBinding.Gamepad(GamepadButtons.LeftThumb),
        ],
    });

    public void EnsureRegistered() { }

    public void SetGameplayContextsEnabled(bool enabled)
    {
        player1Context.SetEnabled(enabled);
        player2Context.SetEnabled(enabled);
    }

    public NesButtons ReadPlayer1() => ReadPad(player1);

    public NesButtons ReadPlayer2() => ReadPad(player2);

    /// <summary>Collects player-relevant controls in display order, excluding internal UI navigation actions.</summary>
    public void CollectRebindRows(List<RombadilControlRebindRow> rows)
    {
        rows.Clear();
        ReadOnlySpan<string> contextOrder = ["Player1", "Player2", "BridgeTrigger", "Emulator", "Engine"];

        for (var c = 0; c < contextOrder.Length; c++)
        {
            var ctx = contextOrder[c];
            var defs = actions.Definitions;

            for (var i = 0; i < defs.Count; i++)
            {
                var def = defs[i];

                if (!def.Id.Context.Equals(ctx, StringComparison.Ordinal))
                    continue;

                AppendDefinitionRows(def, rows);
            }
        }
    }

    /// <summary>Collects active binding pills currently assigned to one control row.</summary>
    public void CollectRowBindings(InputActionId id, int compositeStep, List<RombadilControlBindingSlot> slots)
    {
        slots.Clear();

        if (!actions.TryGetDefinition(id, out var def))
            return;

        var glyphStyle = actions.Devices.ResolveGlyphStyle(actions.Settings.Gamepad.GlyphPreference);
        var bindings = def.Bindings;

        if (compositeStep < 0)
        {
            for (var i = 0; i < bindings.Length; i++)
            {
                var label = FormatPillLabel(prompts.FormatBinding(bindings[i], glyphStyle), bindings[i].IsGamepad);

                if (label.Length > 0)
                    slots.Add(new(i, label, bindings[i].IsGamepad));
            }

            return;
        }

        for (var i = 0; i < bindings.Length; i++)
        {
            var b = bindings[i];

            if (b.Kind is not (InputBindingKind.AxisComposite or InputBindingKind.Vector2Composite)
                || (uint)compositeStep >= (uint)b.Steps.Length)
                continue;

            var step = b.Steps[compositeStep];

            if (!step.IsEmpty)
            {
                var label = FormatPillLabel(prompts.FormatStep(step, glyphStyle), step.IsGamepad);
                slots.Add(new(i, label, step.IsGamepad));
            }
        }
    }

    private static string FormatPillLabel(string raw, bool isGamepad) =>
        raw.Length == 0 ? string.Empty : isGamepad ? $"Pad {raw}" : raw;

    private static void AppendDefinitionRows(InputActionDefinition def, List<RombadilControlRebindRow> rows)
    {
        var category = def.Id.Context is "BridgeTrigger" or "Emulator" or "Engine"
            ? "Emulator"
            : string.IsNullOrWhiteSpace(def.Category) ? def.Id.Context : def.Category;

        if (def.Kind == InputActionKind.Axis)
        {
            var neg = string.IsNullOrWhiteSpace(def.NegativeLabel) ? "Negative" : Capitalize(def.NegativeLabel);
            var pos = string.IsNullOrWhiteSpace(def.PositiveLabel) ? "Positive" : Capitalize(def.PositiveLabel);
            rows.Add(new(def.Id, 0, category, $"{def.DisplayName} ({neg})"));
            rows.Add(new(def.Id, 1, category, $"{def.DisplayName} ({pos})"));
            return;
        }

        if (def.Kind == InputActionKind.Vector2)
        {
            rows.Add(new(def.Id, 0, category, $"{def.DisplayName} Up"));
            rows.Add(new(def.Id, 1, category, $"{def.DisplayName} Down"));
            rows.Add(new(def.Id, 2, category, $"{def.DisplayName} Left"));
            rows.Add(new(def.Id, 3, category, $"{def.DisplayName} Right"));
            return;
        }

        rows.Add(new(def.Id, -1, category, def.DisplayName));
    }

    private static string Capitalize(string value) =>
        value.Length > 0 ? char.ToUpperInvariant(value[0]) + value[1..] : value;

    private static PadHandles DefinePad(
        RootInputActions actions,
        string context,
        string category,
        int playerIndex,
        Keys keyA,
        Keys keyB,
        Keys keyStart,
        Keys keySelect,
        InputBinding dpadKeys)
    {
        var hold = InputActionOptions.DefaultHold;
        var move = InputActionOptions.DefaultMove with { SocdMode = InputSocdMode.Cancel };

        return new()
        {
            DPad = actions.DefineVector2(context, "DPad", "D-Pad", category, playerIndex, move,
                dpadKeys, InputBinding.DPad(), InputBinding.Stick(GamepadStick.Left)),
            A = actions.DefineDigital(context, "A", "A Button", category, playerIndex, hold,
                InputBinding.Key(keyA), InputBinding.Gamepad(GamepadButtons.A)),
            B = actions.DefineDigital(context, "B", "B Button", category, playerIndex, hold,
                InputBinding.Key(keyB), InputBinding.Gamepad(GamepadButtons.X)),
            Start = actions.DefineDigital(context, "Start", "Start", category, playerIndex, hold,
                InputBinding.Key(keyStart), InputBinding.Gamepad(GamepadButtons.Start)),
            Select = actions.DefineDigital(context, "Select", "Select", category, playerIndex, hold,
                InputBinding.Key(keySelect), InputBinding.Gamepad(GamepadButtons.Back)),
        };
    }

    private static NesButtons ReadPad(in PadHandles pad)
    {
        NesButtons buttons = 0;

        if (pad.A.IsDown) buttons |= NesButtons.A;
        if (pad.B.IsDown) buttons |= NesButtons.B;
        if (pad.Start.IsDown) buttons |= NesButtons.Start;
        if (pad.Select.IsDown) buttons |= NesButtons.Select;

        var dpad = pad.DPad.Value;

        if (dpad.X < -StickThreshold) buttons |= NesButtons.Left;
        else if (dpad.X > StickThreshold) buttons |= NesButtons.Right;

        if (dpad.Y < -StickThreshold) buttons |= NesButtons.Up;
        else if (dpad.Y > StickThreshold) buttons |= NesButtons.Down;

        return buttons;
    }

    private struct EmulatorHandles
    {
        public DigitalAction Bridge;
        public DigitalAction Pause;
        public DigitalAction FastForward;
        public DigitalAction Reset;
        public DigitalAction QuickSave;
        public DigitalAction QuickLoad;
        public DigitalAction Mute;
        public AxisAction Speed;
        public AxisAction Volume;
    }

    private struct PadHandles
    {
        public Vector2Action DPad;
        public DigitalAction A;
        public DigitalAction B;
        public DigitalAction Start;
        public DigitalAction Select;
    }

    private struct RebindState
    {
        public InputActionId ActionId;
        public int CompositeStep;
        public int BindingIndex;
    }
}
