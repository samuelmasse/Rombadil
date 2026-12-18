namespace Rombadil;

public partial class RombadilControls
{
    private const InputCaptureFilter CaptureFilter =
        InputCaptureFilter.Keyboard | InputCaptureFilter.Gamepad | InputCaptureFilter.AllowModifiers;

    /// <summary>Begins interactive press-to-bind capture (<paramref name="bindingIndex"/> = <c>-1</c> adds a new binding).</summary>
    public void BeginRebind(InputActionId id, int compositeStep, int bindingIndex)
    {
        rebind.ActionId = id;
        rebind.CompositeStep = compositeStep;
        rebind.BindingIndex = bindingIndex;
        var filter = id == emulator.Bridge.Id ? InputCaptureFilter.Gamepad : CaptureFilter;
        capture.Begin(id, bindingIndex, filter);
    }

    /// <summary>Cancels active press-to-bind capture if running.</summary>
    public void CancelRebind()
    {
        capture.Cancel();
        ResetRebindTarget();
    }

    /// <summary>Polls press-to-bind capture; returns <c>1</c> when bound, <c>-1</c> when cancelled, or <c>0</c> while listening.</summary>
    public int PollRebind()
    {
        if (!capture.IsCapturing)
            return 0;

        var captured = capture.Poll(out var cancelled);

        if (cancelled)
        {
            ResetRebindTarget();
            return -1;
        }

        if (captured == null)
            return 0;

        ApplyCaptured(rebind.ActionId, rebind.CompositeStep, rebind.BindingIndex, captured);
        ResetRebindTarget();
        return 1;
    }

    /// <summary>Removes one binding slot from a digital action or clears one step from a composite binding.</summary>
    public void ClearBinding(InputActionId id, int compositeStep, int bindingIndex)
    {
        CancelRebind();

        if (!actions.TryGetDefinition(id, out var def))
            return;

        if (compositeStep < 0)
        {
            RemoveDigitalBinding(id, def, bindingIndex);
            return;
        }

        ApplyCompositeStep(id, def, compositeStep, bindingIndex, default);
    }

    /// <summary>Restores all keyboard and gamepad bindings to factory defaults.</summary>
    public void ResetDefaults()
    {
        CancelRebind();
        actions.ResetAll();
    }

    private void ResetRebindTarget()
    {
        rebind.ActionId = default;
        rebind.CompositeStep = -1;
        rebind.BindingIndex = -1;
    }

    private void ApplyCaptured(InputActionId id, int compositeStep, int bindingIndex, InputBinding captured)
    {
        if (!actions.TryGetDefinition(id, out var def))
            return;

        if (compositeStep >= 0)
        {
            ClearSameContextStepConflicts(id, captured.Primary);
            ApplyCompositeStep(id, def, compositeStep, bindingIndex, captured.Primary);
            return;
        }

        ClearSameContextDigitalConflicts(id, captured);
        ApplyDigitalBinding(id, def, bindingIndex, captured);
    }

    private void ApplyDigitalBinding(InputActionId id, InputActionDefinition def, int bindingIndex, InputBinding captured)
    {
        var bindings = def.Bindings;
        var updated = new List<InputBinding>(bindings.Length + 1);

        if (bindingIndex >= 0 && bindingIndex < bindings.Length)
        {
            for (var i = 0; i < bindings.Length; i++)
            {
                if (i == bindingIndex)
                    updated.Add(captured);
                else if (!bindings[i].Equals(captured))
                    updated.Add(bindings[i]);
            }
        }
        else
        {
            for (var i = 0; i < bindings.Length; i++)
            {
                if (bindings[i].Equals(captured))
                    return;

                updated.Add(bindings[i]);
            }

            updated.Add(captured);
        }

        actions.SetBindings(id, CollectionsMarshal.AsSpan(updated));
    }

    private void RemoveDigitalBinding(InputActionId id, InputActionDefinition def, int bindingIndex)
    {
        var bindings = def.Bindings;

        if ((uint)bindingIndex >= (uint)bindings.Length)
            return;

        var updated = new List<InputBinding>(bindings.Length - 1);

        for (var i = 0; i < bindings.Length; i++)
        {
            if (i != bindingIndex)
                updated.Add(bindings[i]);
        }

        actions.SetBindings(id, CollectionsMarshal.AsSpan(updated));
    }

    private void ApplyCompositeStep(
        InputActionId id,
        InputActionDefinition def,
        int stepIndex,
        int bindingIndex,
        InputStep replacement)
    {
        var compositeKind = def.Kind == InputActionKind.Vector2
            ? InputBindingKind.Vector2Composite
            : InputBindingKind.AxisComposite;
        var stepCount = def.Kind == InputActionKind.Vector2 ? 4 : 2;

        if ((uint)stepIndex >= (uint)stepCount)
            return;

        var bindings = def.Bindings;
        var updated = new List<InputBinding>(bindings.Length + 1);

        for (var i = 0; i < bindings.Length; i++)
            updated.Add(bindings[i]);

        if (bindingIndex < 0)
        {
            if (replacement.IsEmpty || HasCompositeStep(updated, compositeKind, stepIndex, replacement))
                return;

            var openIndex = FindCompositeWithEmptyStep(updated, compositeKind, stepIndex);

            if (openIndex >= 0)
            {
                updated[openIndex] = ReplaceCompositeStep(updated[openIndex], stepIndex, replacement);
            }
            else
            {
                var steps = new InputStep[stepCount];
                steps[stepIndex] = replacement;
                updated.Add(new(compositeKind, steps, InputBindingProcessors.Default));
            }
        }
        else if ((uint)bindingIndex < (uint)updated.Count && updated[bindingIndex].Kind == compositeKind)
        {
            updated[bindingIndex] = ReplaceCompositeStep(updated[bindingIndex], stepIndex, replacement);

            if (!replacement.IsEmpty)
                ClearDuplicateCompositeStep(updated, compositeKind, stepIndex, bindingIndex, replacement);
        }
        else return;

        PruneEmptyComposites(updated);
        actions.SetBindings(id, CollectionsMarshal.AsSpan(updated));
    }

    private void ClearSameContextDigitalConflicts(InputActionId targetId, InputBinding captured)
    {
        var defs = actions.Definitions;

        for (var i = 0; i < defs.Count; i++)
        {
            var def = defs[i];

            if (def.Id == targetId || !SharesConflictScope(def.Id.Context, targetId.Context))
                continue;

            var changed = false;
            var remaining = new List<InputBinding>(def.Bindings.Length);

            for (var s = 0; s < def.Bindings.Length; s++)
            {
                var existing = def.Bindings[s];

                if (existing.Equals(captured))
                {
                    changed = true;
                    continue;
                }

                if (captured.Kind == InputBindingKind.Single
                    && existing.Kind is InputBindingKind.AxisComposite or InputBindingKind.Vector2Composite
                    && TryStripCompositeStep(existing, captured.Primary, out var stripped))
                {
                    changed = true;

                    if (stripped != null)
                        remaining.Add(stripped);

                    continue;
                }

                remaining.Add(existing);
            }

            if (changed)
                actions.SetBindings(def.Id, CollectionsMarshal.AsSpan(remaining));
        }
    }

    private void ClearSameContextStepConflicts(InputActionId targetId, InputStep step)
    {
        if (step.IsEmpty)
            return;

        var defs = actions.Definitions;

        for (var i = 0; i < defs.Count; i++)
        {
            var def = defs[i];

            if (def.Id == targetId || !SharesConflictScope(def.Id.Context, targetId.Context))
                continue;

            var changed = false;
            var updated = new List<InputBinding>(def.Bindings.Length);

            for (var b = 0; b < def.Bindings.Length; b++)
            {
                var binding = def.Bindings[b];

                if (binding.Kind == InputBindingKind.Single && binding.Primary == step)
                {
                    changed = true;
                    continue;
                }

                if (binding.Kind is InputBindingKind.AxisComposite or InputBindingKind.Vector2Composite
                    && TryStripCompositeStep(binding, step, out var stripped))
                {
                    changed = true;

                    if (stripped != null)
                        updated.Add(stripped);

                    continue;
                }

                updated.Add(binding);
            }

            if (changed)
                actions.SetBindings(def.Id, CollectionsMarshal.AsSpan(updated));
        }
    }

    private static bool SharesConflictScope(string contextA, string contextB) =>
        contextA.Equals(contextB, StringComparison.Ordinal)
        || (IsEmulatorShortcutContext(contextA) && IsEmulatorShortcutContext(contextB));

    private static bool IsEmulatorShortcutContext(string context) =>
        context is "BridgeTrigger" or "Emulator" or "Engine";
}
