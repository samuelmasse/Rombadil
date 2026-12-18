namespace Rombadil;

/// <summary>Registers 2-player NES controller and emulator actions onto <see cref="RootInputActions"/>.</summary>
[Root]
public class RombadilControls
{
    private const float StickThreshold = 0.4f;
    private const int AnyPlayer = InputPlayerRouting.AnyPlayer;

    private readonly DigitalAction pause;
    private readonly DigitalAction fastForward;
    private readonly DigitalAction reset;
    private readonly AxisAction speed;
    private readonly PadHandles player1;
    private readonly PadHandles player2;

    public DigitalAction Pause => pause;
    public DigitalAction FastForward => fastForward;
    public DigitalAction Reset => reset;
    public AxisAction Speed => speed;

    public RombadilControls(RootInputActions actions)
    {
        actions.SetPlayerRouting(0, InputPlayerRouting.KeyboardAndGamepad(0));
        actions.SetPlayerRouting(1, InputPlayerRouting.KeyboardAndGamepad(1));

        actions.DefineContext("Emulator", InputPriority.Gameplay + 5, InputBlockPolicy.PassThrough, true);
        actions.DefineContext("Player1", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);
        actions.DefineContext("Player2", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);

        var exact = InputActionOptions.DefaultDigital;
        var exactAxis = InputActionOptions.DefaultAxis with { ModifierMatch = InputModifierMatch.Exact };

        pause = actions.DefineDigital("Emulator", "Pause", "Pause / Resume", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.Escape));
        fastForward = actions.DefineDigital("Emulator", "FastForward", "Toggle Fast-Forward", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.P));
        reset = actions.DefineDigital("Emulator", "Reset", "Reset Console", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.R, InputModifierMask.Control));
        speed = actions.DefineAxis("Emulator", "Speed", "Emulation Speed", "Emulator", AnyPlayer, exactAxis,
            InputBinding.Axis(Keys.LeftBracket, Keys.RightBracket))
            .WithLabels("slower", "faster");

        player1 = DefinePad(actions, "Player1", "Player 1", 0,
            Keys.S, Keys.A, Keys.W, Keys.Q, InputBinding.Arrows());
        player2 = DefinePad(actions, "Player2", "Player 2", 1,
            Keys.F, Keys.D, Keys.R, Keys.E, InputBinding.Vec2(Keys.U, Keys.J, Keys.H, Keys.K));
    }

    public NesButtons ReadPlayer1() => ReadPad(player1);

    public NesButtons ReadPlayer2() => ReadPad(player2);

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
            A = actions.DefineDigital(context, "A", "A Button", category, playerIndex, hold,
                InputBinding.Key(keyA), InputBinding.Gamepad(GamepadButtons.A)),
            B = actions.DefineDigital(context, "B", "B Button", category, playerIndex, hold,
                InputBinding.Key(keyB), InputBinding.Gamepad(GamepadButtons.X)),
            Start = actions.DefineDigital(context, "Start", "Start", category, playerIndex, hold,
                InputBinding.Key(keyStart), InputBinding.Gamepad(GamepadButtons.Start)),
            Select = actions.DefineDigital(context, "Select", "Select", category, playerIndex, hold,
                InputBinding.Key(keySelect), InputBinding.Gamepad(GamepadButtons.Back)),
            DPad = actions.DefineVector2(context, "DPad", "D-Pad", category, playerIndex, move,
                dpadKeys, InputBinding.DPad(), InputBinding.Stick(GamepadStick.Left)),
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

    private struct PadHandles
    {
        public DigitalAction A;
        public DigitalAction B;
        public DigitalAction Start;
        public DigitalAction Select;
        public Vector2Action DPad;
    }
}
