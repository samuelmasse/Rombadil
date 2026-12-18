namespace Rombadil;

[Rombadil]
public class RombadilRunState(
    RootBackbuffer backbuffer,
    RootCanvas canvas,
    RootInput input,
    RootInputActions actions,
    RootMouse mouse,
    RootSprites sprites,
    RootUi ui,
    RootPerf perf,
    PerfOverlayWindowState windowState,
    RombadilControls controls,
    RombadilScope scope,
    RombadilRom rom,
    RombadilAudio audio,
    RombadilBatterySave batterySave,
    RombadilEmulator emulator,
    RombadilFramebuffer framebuffer,
    RombadilScreenTexture screenTexture,
    RombadilSettings settings,
    RombadilSession session,
    RombadilOsd osd,
    RombadilPerfSection perfSection,
    RombadilPromptHelper prompts,
    RombadilBridgeMenu bridgeMenu,
    RombadilPauseMenu pauseMenu,
    RombadilOsdMenu osdMenu) : State
{
    private const double CursorHideDelay = 1.0;
    private const float NtscPixelAspect = 8f / 7f;
    private const int OverscanTopBottomPixels = 8;

    private RunState s;

    public override void Load()
    {
        s = new() { Speed = 1.0 };

        s.Surface = ui.Surfaces.Create(() => ui.Default.CurrentScale, 10f);
        bridgeMenu.Create(s.Surface.Root);
        pauseMenu.Create(s.Surface.Root);
        osdMenu.Create(s.Surface.Root);

        session.BindActiveGame(
            rom,
            emulator.Region,
            () => SetPaused(false),
            ResetConsole,
            emulator.SaveState,
            RestoreEmulatorState);

        osd.ShowInfo(prompts.LaunchHint());
    }

    public override void Unload()
    {
        SetBridgeActive(false);
        s.PauseLease.Dispose();
        windowState.CancelEdit();
        controls.CancelRebind();
        session.UnbindActiveGame();
        SetCursorHidden(false);
        s.Surface?.Dispose();
        s.Surface = null;
        ui.Mouse.Release();

        scope.Scope<RombadilLoaderScope>()
            .Run(x => x.Get<RombadilRuntimeUnloader>().Run());
    }

    public override void Update(double delta)
    {
        osd.Update(delta);
        emulator.SyncPalette(settings.Palette);
        UpdateCursor(delta);
        HandleInput();

        bool halted = s.Paused || s.BridgeActive;
        audio.SetOutputGain(halted ? 0f : settings.EffectiveAudioGain);
        long cycles = TimeStep(delta, halted, out double effectiveSpeed);

        if (!halted && cycles > 0)
        {
            emulator.SetButtons1(controls.ReadPlayer1());
            emulator.SetButtons2(controls.ReadPlayer2());
            long overshoot = emulator.Step(cycles);
            s.CycleAccumulator -= overshoot;
        }

        if (!halted)
            audio.Pump(effectiveSpeed);

        batterySave.Update(delta);
        session.UpdateBridgeStatus(s.BridgeActive, s.Speed, s.FullSpeed);
        perfSection.UpdateStatus(effectiveSpeed, halted, s.FullSpeed);
    }

    public override void Render()
    {
        backbuffer.Clear((0f, 0f, 0f, 1f));
        screenTexture.Upload(framebuffer.Pixels);
    }

    public override void Draw()
    {
        Vec2 size = canvas.Size;

        if (size.X <= 0 || size.Y <= 0)
            return;

        int cropY = settings.OverscanCrop ? OverscanTopBottomPixels : 0;
        int srcHeight = NesPpu.ScreenHeight - cropY * 2;
        float pixelAspect = settings.AspectMode == RombadilAspectMode.Ntsc ? NtscPixelAspect : 1f;
        Vec2 drawSize = ComputeDrawSize(size, NesPpu.ScreenWidth, srcHeight, pixelAspect, settings.IntegerScaling);
        Vec2 offset = (MathF.Floor((size.X - drawSize.X) * 0.5f), MathF.Floor((size.Y - drawSize.Y) * 0.5f));

        sprites.Batch.Draw(
            screenTexture.Texture,
            offset,
            drawSize,
            (0f, cropY),
            (NesPpu.ScreenWidth, srcHeight),
            (1f, 1f, 1f, 1f),
            SpriteBatchRotation.None,
            SpriteBatchFlip.None);
    }

    private static Vec2 ComputeDrawSize(Vec2 viewport, int srcW, int srcH, float pixelAspect, bool integerScaling)
    {
        float correctedWidth = srcW * pixelAspect;
        float targetAspect = correctedWidth / srcH;

        if (integerScaling)
        {
            int scale = (int)MathF.Floor(MathF.Min(viewport.X / correctedWidth, viewport.Y / srcH));

            if (scale >= 1)
                return new(MathF.Round(correctedWidth * scale), srcH * scale);
        }

        float windowAspect = viewport.X / viewport.Y;
        return windowAspect > targetAspect
            ? new(viewport.Y * targetAspect, viewport.Y)
            : new(viewport.X, viewport.X / targetAspect);
    }

    private long TimeStep(double dt, bool halted, out double effectiveSpeed)
    {
        if (halted || dt <= 0)
        {
            if (halted)
                s.CycleAccumulator = 0;

            effectiveSpeed = s.Speed;
            return 0;
        }

        if (s.FullSpeed)
        {
            s.CycleAccumulator = 0;
            double instant = emulator.CyclesPerFrame / (dt * emulator.CpuHz);
            s.SmoothedEffectiveSpeed = 0.95 * s.SmoothedEffectiveSpeed + 0.05 * instant;
            effectiveSpeed = s.SmoothedEffectiveSpeed;
            return emulator.CyclesPerFrame;
        }

        s.CycleAccumulator += dt * emulator.CpuHz * s.Speed;
        double maxCycles = emulator.CyclesPerFrame * 2 * s.Speed;

        if (s.CycleAccumulator > maxCycles)
            s.CycleAccumulator = maxCycles;

        long cycles = (long)s.CycleAccumulator;
        s.CycleAccumulator -= cycles;
        s.SmoothedEffectiveSpeed = s.Speed;
        effectiveSpeed = s.Speed;
        return cycles;
    }

    private void HandleInput()
    {
        var wasCapturing = controls.IsCapturingRebind;
        controls.PollRebind();

        if (wasCapturing || controls.IsCapturingRebind)
        {
            ui.Input.Cancel.Consume();
            return;
        }

        if (windowState.ConsumeEscape() || perf.IsCapturingInput
            || actions.TextEntryContext.IsActive || actions.RebindCaptureContext.IsActive)
            return;

        if (s.Paused) { HandlePausedInput(); return; }

        if (controls.Pause.WasPressed) { SetPaused(true); return; }

        HandleGameplayHotkeys();

        if (s.WaitForBridgeRelease && !controls.Bridge.IsDown)
            s.WaitForBridgeRelease = false;

        SetBridgeActive(!s.WaitForBridgeRelease && controls.Bridge.IsDown);
    }

    private void HandlePausedInput()
    {
        if (!ui.Input.Cancel.WasPressed && !controls.Pause.WasPressed)
            return;

        ui.Input.Cancel.Consume();

        if (session.CurrentPage != RombadilMenuPage.Main)
            session.SetPage(RombadilMenuPage.Main);
        else SetPaused(false);
    }

    private void HandleGameplayHotkeys()
    {
        if (controls.FastForward.WasPressed)
        {
            s.FullSpeed = !s.FullSpeed;
            osd.ShowInfo(s.FullSpeed ? "Fast-Forward: On" : "Fast-Forward: Off");
        }

        if (controls.Reset.WasPressed) session.ResetGame();
        if (controls.QuickSave.WasPressed) session.SaveStateSlot(settings.ActiveSaveSlot);
        if (controls.QuickLoad.WasPressed) session.LoadStateSlot(settings.ActiveSaveSlot);

        if (controls.Mute.WasPressed)
        {
            settings.ToggleMute();
            osd.ShowInfo(settings.Muted ? "Audio: Muted" : $"Audio: {settings.MasterVolume}%");
        }

        float volMag = MathF.Abs(controls.Volume.Value);
        float speedMag = MathF.Abs(controls.Speed.Value);
        int volStep = volMag >= speedMag ? controls.Volume.DigitalStep : 0;

        if (volStep != 0)
        {
            settings.AdjustVolume(volStep * 5);
            osd.ShowInfo(settings.Muted ? "Audio: Muted" : $"Volume: {settings.MasterVolume}%");
        }

        if (!s.FullSpeed)
        {
            int speedStep = speedMag >= volMag ? controls.Speed.DigitalStep : 0;

            if (speedStep < 0 && s.Speed > 0.25) SetSpeed(s.Speed / 2);
            else if (speedStep > 0 && s.Speed < 8.0) SetSpeed(s.Speed * 2);
        }
    }

    private void SetSpeed(double next) { s.Speed = next; osd.ShowInfo($"Speed: {s.Speed:0.##}x"); }

    private void SetPaused(bool paused)
    {
        if (s.Paused == paused) return;
        s.Paused = paused;
        session.SetPaused(paused);

        if (paused)
        {
            SetBridgeActive(false);
            s.PauseLease = controls.PauseMenuContext.Acquire();
            ui.Focus.SetKeyboardMode(true);
            audio.Drop();
            SetCursorHidden(false);
        }
        else
        {
            windowState.CancelEdit();
            controls.CancelRebind();
            s.PauseLease.Dispose();
            s.WaitForBridgeRelease = controls.Bridge.IsDown;
        }
    }

    private void SetBridgeActive(bool active)
    {
        if (s.BridgeActive == active) return;
        s.BridgeActive = active;
        session.UpdateBridgeStatus(active, s.Speed, s.FullSpeed);

        if (active)
        {
            s.BridgeLease = controls.BridgeContext.Acquire();
            controls.SetGameplayContextsEnabled(false);
            audio.Drop();
            s.CycleAccumulator = 0;
        }
        else
        {
            s.BridgeLease.Dispose();
            controls.SetGameplayContextsEnabled(true);
        }
    }

    private void ResetConsole() { emulator.Reset(); audio.Drop(); s.CycleAccumulator = 0; }

    private (bool Ok, string? Error) RestoreEmulatorState(byte[] data)
    {
        if (!emulator.TryLoadState(data, out var error)) return (false, error);
        audio.Drop();
        s.CycleAccumulator = 0;
        return (true, null);
    }

    private void UpdateCursor(double delta)
    {
        if (s.Paused || perf.IsVisible || mouse.Position != s.CursorPosition)
        {
            s.CursorPosition = mouse.Position;
            s.CursorIdleSeconds = 0;
            SetCursorHidden(false);
            return;
        }

        s.CursorIdleSeconds += delta;
        if (s.CursorIdleSeconds >= CursorHideDelay) SetCursorHidden(true);
    }

    private void SetCursorHidden(bool hidden)
    {
        if (s.CursorHidden == hidden) return;
        s.CursorHidden = hidden;
        input.CursorMode = hidden ? CursorMode.Hidden : CursorMode.Normal;
    }

    private struct RunState
    {
        public UiSurface? Surface;
        public InputContextLease PauseLease;
        public InputContextLease BridgeLease;
        public double CycleAccumulator;
        public double Speed;
        public double SmoothedEffectiveSpeed;
        public bool Paused;
        public bool BridgeActive;
        public bool WaitForBridgeRelease;
        public bool FullSpeed;
        public double CursorIdleSeconds;
        public Vec2 CursorPosition;
        public bool CursorHidden;
    }
}
