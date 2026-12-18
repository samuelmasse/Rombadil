namespace Rombadil;

[Rombadil]
public class RombadilRunState(
    RootBackbuffer backbuffer,
    RootCanvas canvas,
    RootInput input,
    RootMouse mouse,
    RootSprites sprites,
    RombadilControls controls,
    RombadilScope scope,
    RombadilAudio audio,
    RombadilBatterySave batterySave,
    RombadilEmulator emulator,
    RombadilFramebuffer framebuffer,
    RombadilScreenTexture screenTexture) : State
{
    private const double CursorHideDelay = 1.0;

    private readonly Stopwatch sw = new();

    private double cycleAccumulator;
    private double speed = 1.0;
    private double smoothedEffectiveSpeed;
    private bool paused;
    private bool fullSpeed;
    private double cursorIdleSeconds;
    private Vec2 cursorPosition;
    private bool cursorHidden;

    public override void Unload() =>
        scope.Scope<RombadilLoaderScope>()
            .Run(x => x.Get<RombadilRuntimeUnloader>().Run());

    public override void Update(double delta)
    {
        UpdateCursor(delta);

        long cycles = TimeStep(out double effectiveSpeed);

        EmulatorInput();

        var c1 = controls.ReadPlayer1();
        var c2 = controls.ReadPlayer2();

        if (!paused && cycles > 0)
        {
            emulator.SetButtons1(c1);
            emulator.SetButtons2(c2);

            long overshoot = emulator.Step(cycles);
            cycleAccumulator -= overshoot;
        }

        audio.Pump(effectiveSpeed);
        batterySave.Update(delta);
    }

    public override void Render()
    {
        backbuffer.Clear();
        screenTexture.Upload(framebuffer.Pixels);
    }

    public override void Draw()
    {
        Vec2 size = canvas.Size;
        if (size.X <= 0 || size.Y <= 0)
            return;

        float targetAspect = (NesPpu.ScreenWidth * 8f / 7f) / NesPpu.ScreenHeight;
        float windowAspect = size.X / size.Y;

        Vec2 drawSize = windowAspect > targetAspect
            ? new(size.Y * targetAspect, size.Y)
            : new(size.X, size.X / targetAspect);

        var texture = screenTexture.Texture;
        sprites.Batch.Draw(
            texture,
            (size - drawSize) / 2,
            drawSize,
            Vec2.Zero,
            texture.Size,
            (1f, 1f, 1f, 1f),
            SpriteBatchRotation.None,
            SpriteBatchFlip.None);
    }

    private long TimeStep(out double effectiveSpeed)
    {
        var dt = sw.Elapsed.TotalSeconds;
        sw.Restart();

        if (fullSpeed)
        {
            cycleAccumulator = 0;
            double instant = dt > 0 ? RombadilNesTiming.CyclesPerFrame / (dt * RombadilNesTiming.CpuHz) : 1.0;
            smoothedEffectiveSpeed = 0.95 * smoothedEffectiveSpeed + 0.05 * instant;
            effectiveSpeed = smoothedEffectiveSpeed;
            return RombadilNesTiming.CyclesPerFrame;
        }

        cycleAccumulator += dt * RombadilNesTiming.CpuHz * speed;

        double maxCycles = RombadilNesTiming.CyclesPerFrame * 2 * speed;
        if (cycleAccumulator > maxCycles)
            cycleAccumulator = maxCycles;

        long cycles = (long)cycleAccumulator;
        cycleAccumulator -= cycles;
        smoothedEffectiveSpeed = speed;
        effectiveSpeed = speed;
        return cycles;
    }

    private void EmulatorInput()
    {
        if (controls.FastForward.WasPressed)
            fullSpeed = !fullSpeed;

        if (controls.Pause.WasPressed)
            paused = !paused;

        if (controls.Reset.WasPressed)
        {
            emulator.Reset();
            audio.Drop();
        }

        if (!fullSpeed)
        {
            var speedStep = controls.Speed.DigitalStep;

            if (speedStep < 0 && speed > 0.25)
                speed /= 2;
            else if (speedStep > 0 && speed < 8.0)
                speed *= 2;
        }
    }

    private void UpdateCursor(double delta)
    {
        if (mouse.Position != cursorPosition)
        {
            cursorPosition = mouse.Position;
            cursorIdleSeconds = 0;
            ShowCursor();
            return;
        }

        cursorIdleSeconds += delta;
        if (cursorIdleSeconds >= CursorHideDelay)
            HideCursor();
    }

    private void ShowCursor()
    {
        if (!cursorHidden)
            return;

        cursorHidden = false;
        input.CursorMode = CursorMode.Normal;
    }

    private void HideCursor()
    {
        if (cursorHidden)
            return;

        cursorHidden = true;
        input.CursorMode = CursorMode.Hidden;
    }
}
