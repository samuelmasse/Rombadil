namespace Rombadil;

/// <summary>Couch-friendly 5-slot Save States screen with active quick-slot selection, timestamps, Save, Load, and Delete.</summary>
[Root]
public class RombadilSaveStatesMenu(
    RootUi ui,
    RombadilStyle s,
    RombadilDraw draw,
    RombadilSettings settings,
    RombadilSession session,
    RombadilPromptHelper prompts)
{
    public void Create(EntMut root, Func<bool> isVisible, Action onBack)
    {
        var slotInfo = new RombadilStateSlotInfo[RombadilSettings.SaveSlotCount];
        var lastRevision = -1;
        var lastRomHash = string.Empty;
        var wasVisible = false;
        EntMut firstSaveBtn = default;

        void RefreshSlots()
        {
            string hash = session.ActiveRom?.Sha256Hex ?? string.Empty;

            if (lastRevision == session.SlotsRevision && lastRomHash == hash)
                return;

            lastRevision = session.SlotsRevision;
            lastRomHash = hash;

            for (int i = 0; i < slotInfo.Length; i++)
                slotInfo[i] = session.GetSlotInfo(i + 1);
        }

        RefreshSlots();

        Node(root, out var panel)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight)
            .InnerSpacingV(12f)
            .OnUpdateF(() =>
            {
                RefreshSlots();
                var visible = isVisible();

                if (visible && !wasVisible && firstSaveBtn != default && ui.Focus.IsKeyboardNavigation)
                    ui.Focus.Focus(firstSaveBtn, true);

                wasVisible = visible;
            });
        {
            Node(panel, out var header)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, RombadilTheme.TabHeight))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight)
                .InnerSpacingV(12f);
            {
                Node(header)
                    .Mutate(s.Heading)
                    .AlignmentV(Alignment.Vertical)
                    .TextV("Save States");

                Node(header)
                    .SizeWeightV(1f);

                Node(header)
                    .Mutate(s.MetaText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((0, 1))
                    .SizeTextRelativeV((1, 0))
                    .TextF(() => prompts.QuickStateHeader());
            }

            Node(panel, out var list)
                .SizeWeightV(1f)
                .SizeRelativeV((1, 0))
                .InnerLayoutV(InnerLayout.VerticalList)
                .InnerSpacingV(8f);
            {
                for (int i = 0; i < RombadilSettings.SaveSlotCount; i++)
                {
                    int slotIndex = i;
                    int slotNumber = i + 1;

                    Node(list, out var row)
                        .SizeWeightTypeV(SizeWeightType.Self)
                        .SizeRelativeV((1, 0))
                        .SizeV((0, 54f))
                        .PaddingV((14f, 8f, 12f, 8f))
                        .InnerLayoutV(InnerLayout.HorizontalList)
                        .InnerSizingV(InnerSizing.HorizontalWeight)
                        .InnerSpacingV(10f)
                        .ColorF(() => RombadilDraw.RowFill(row, false))
                        .OnDrawF(() => draw.DrawOptionRowChrome(row, false));
                    {
                        Node(row)
                            .Mutate(n => s.PillButton(n, () => settings.ActiveSaveSlot == slotNumber, false))
                            .AlignmentV(Alignment.Vertical)
                            .SizeTextRelativeV((0, 0))
                            .SizeV((102f, 36f))
                            .TextF(() => settings.ActiveSaveSlot == slotNumber ? $"● Slot {slotNumber}" : $"Slot {slotNumber}")
                            .OnClickF(() => settings.ActiveSaveSlot = slotNumber);

                        Node(row)
                            .Mutate(s.BodyText)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .TextColorF(() => slotInfo[slotIndex].Exists ? RombadilTheme.TextPrimary : RombadilTheme.TextMuted)
                            .TextF(() => slotInfo[slotIndex].Exists && slotInfo[slotIndex].SavedLocalTime.HasValue
                                ? slotInfo[slotIndex].SavedLocalTime!.Value.ToString("MMM dd, HH:mm:ss")
                                : "Empty");

                        Node(row, out var saveBtn)
                            .Mutate(n => s.PillButton(n, () => settings.ActiveSaveSlot == slotNumber, false))
                            .AlignmentV(Alignment.Vertical)
                            .SizeV((0, 36f))
                            .TextV("Save")
                            .OnClickF(() =>
                            {
                                session.SaveStateSlot(slotNumber);
                                RefreshSlots();
                            });

                        if (i == 0)
                            firstSaveBtn = saveBtn;

                        Node(row)
                            .Mutate(s.CompactButton)
                            .AlignmentV(Alignment.Vertical)
                            .SizeV((0, 36f))
                            .TextV("Load")
                            .IsDisabledF(() => !slotInfo[slotIndex].Exists)
                            .OnClickF(() =>
                            {
                                if (session.LoadStateSlot(slotNumber))
                                    session.ResumeGame();
                            });

                        Node(row)
                            .Mutate(s.CompactButton)
                            .AlignmentV(Alignment.Vertical)
                            .SizeTextRelativeV((0, 0))
                            .SizeV((36f, 36f))
                            .TextPaddingV((0, 0, 0, 0))
                            .TextV("×")
                            .IsDisabledF(() => !slotInfo[slotIndex].Exists)
                            .OnClickF(() =>
                            {
                                session.DeleteStateSlot(slotNumber);
                                RefreshSlots();
                            });
                    }
                }
            }

            Node(panel)
                .Mutate(s.Divider);

            Node(panel, out var bottomRow)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, RombadilTheme.CompactButtonHeight))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight);
            {
                Node(bottomRow)
                    .SizeWeightV(1f);

                Node(bottomRow)
                    .Mutate(s.CompactButton)
                    .TextV("Back")
                    .OnClickF(onBack);
            }
        }
    }
}
