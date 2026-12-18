namespace Rombadil;

/// <summary>Formats concise, live, device-aware input prompts for legends and on-screen hints.</summary>
[Root]
public class RombadilPromptHelper(RootInputActions actions, RootInputPrompts prompts)
{
    public string HomeLegend()
    {
        string confirm = Prompt("Ui.Confirm", "Enter");
        string page = PageSwitchHint();
        return $"[{confirm}] Select   ·   {page} Switch Tab   ·   Drop ROM or folder";
    }

    public string SourcesLegend()
    {
        string confirm = Prompt("Ui.Confirm", "Enter");
        string cancel = Prompt("Ui.Cancel", "Esc");
        return $"[{confirm}] Open / Add   ·   [{cancel}] Up / Back";
    }

    public string PauseLegend()
    {
        string confirm = Prompt("Ui.Confirm", "Enter");
        string cancel = Prompt("Ui.Cancel", "Esc");
        return $"[{confirm}] Select   ·   [{cancel}] Resume";
    }

    public string SettingsLegend()
    {
        string cancel = Prompt("Ui.Cancel", "Esc");
        string page = PageSwitchHint();
        return $"[◄►] Adjust   ·   {page} Switch Tab   ·   [{cancel}] Back";
    }

    public string ControlsLegend()
    {
        string confirm = Prompt("Ui.Confirm", "Enter");
        string cancel = Prompt("Ui.Cancel", "Esc");
        string page = PageSwitchHint();
        return $"[{confirm}] Rebind   ·   {page} Category   ·   [{cancel}] Back";
    }

    public string SaveStatesLegend()
    {
        string save = ShortcutPrompt("Emulator", "QuickSave", "F5");
        string load = ShortcutPrompt("Emulator", "QuickLoad", "F9");
        string cancel = Prompt("Ui.Cancel", "Esc");
        return $"[{save}] Quick Save   ·   [{load}] Quick Load   ·   [{cancel}] Back";
    }

    public string QuickStateHeader()
    {
        string save = ShortcutPrompt("Emulator", "QuickSave", "F5");
        string load = ShortcutPrompt("Emulator", "QuickLoad", "F9");
        return $"[{save}] Save  ·  [{load}] Load";
    }

    public string LaunchHint()
    {
        if (actions.Devices.ActiveDevice == InputDeviceKind.Gamepad)
            return $"Hold [{BridgeTriggerLabel()}] for Controls";

        string pause = Prompt("Emulator.Pause", "Esc");
        string save = Prompt("Emulator.QuickSave", "F5");
        string load = Prompt("Emulator.QuickLoad", "F9");
        return $"[{pause}] Menu   ·   [{save}] Quick Save   ·   [{load}] Quick Load";
    }

    public string BridgeTriggerLabel()
    {
        string text = BridgeActionKey("BridgeTrigger", "Bridge", string.Empty);
        return text.Length > 0 ? text : prompts.FormatStep(InputStep.GamepadAxis(GamepadAxis.LeftTrigger), ResolveGlyphStyle());
    }

    public string BridgeActionKey(string context, string name, string fallback)
    {
        if (!actions.TryGetDefinition(new InputActionId(context, name), out var def))
            return fallback;

        var style = ResolveGlyphStyle();
        var bindings = def.Bindings;

        for (var i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].Kind == InputBindingKind.Single && bindings[i].IsGamepad)
                return prompts.FormatStep(bindings[i].Primary, style);
        }

        return fallback;
    }

    public string BridgeAxisKey(string context, string name, string fallback)
    {
        if (!actions.TryGetDefinition(new InputActionId(context, name), out var def))
            return fallback;

        var style = ResolveGlyphStyle();
        var bindings = def.Bindings;

        for (var i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].Kind != InputBindingKind.AxisComposite || !bindings[i].IsGamepad)
                continue;

            var steps = bindings[i].Steps;
            string neg = prompts.FormatStep(steps[0], style);
            string pos = prompts.FormatStep(steps[1], style);
            return $"{neg} / {pos}";
        }

        return fallback;
    }

    private string ShortcutPrompt(string context, string name, string kbFallback)
    {
        if (actions.Devices.ActiveDevice == InputDeviceKind.Gamepad)
        {
            string key = BridgeActionKey(context, name, string.Empty);
            if (key.Length > 0)
                return $"{BridgeTriggerLabel()}+{key}";
        }

        return Prompt($"{context}.{name}", kbFallback);
    }

    private GamepadGlyphStyle ResolveGlyphStyle() =>
        actions.Devices.ResolveGlyphStyle(actions.Settings.Gamepad.GlyphPreference);

    private string PageSwitchHint()
    {
        string prev = Prompt("Ui.PagePrev", "[");
        string next = Prompt("Ui.PageNext", "]");
        return prev == "[" && next == "]" ? "[ / ]" : $"[{prev}/{next}]";
    }

    private string Prompt(string actionName, string fallback)
    {
        string text = prompts.FormatPrimary(actionName);
        return string.IsNullOrWhiteSpace(text) ? fallback : text;
    }
}
