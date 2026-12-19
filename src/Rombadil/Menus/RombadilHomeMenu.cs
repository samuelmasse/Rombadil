namespace Rombadil;

/// <summary>Couch-friendly Home screen with Library and Recent tabs, Sources manager, Controls, Settings, and error banner.</summary>
[Root]
public class RombadilHomeMenu(
    RootUi ui,
    RombadilStyle s,
    RombadilIconTexture iconTexture,
    RombadilLibraryView libraryView,
    RombadilRecentView recentView,
    RombadilSourcesMenu sourcesMenu,
    RombadilLibraryNavState libraryNav,
    RombadilSession session,
    RombadilOsd osd,
    RombadilPromptHelper prompts,
    RombadilControlsMenu controlsMenu,
    RombadilSettingsMenu settingsMenu,
    RombadilOsdMenu osdMenu)
{
    public Action Create(EntMut root)
    {
        var activeTab = 0;
        libraryNav.HomeOnLibraryTab = true;
        EntMut sourcesBtn = default;
        EntMut controlsBtn = default;
        EntMut settingsBtn = default;
        EntMut returnBtn = default;
        EntMut libraryTabBtn = default;
        EntMut recentTabBtn = default;
        Action focusLibrary = null!;
        Action refreshLibrary = null!;
        Action focusRecent = null!;
        Action refreshSources = null!;
        Func<string> libraryStatus = () => "NES EMULATOR";
        Func<string> recentStatus = () => "RECENT GAMES";

        bool IsTabFocused() =>
            (libraryTabBtn != default && libraryTabBtn.IsFocusedR)
            || (recentTabBtn != default && recentTabBtn.IsFocusedR);

        void FocusActiveTab()
        {
            if (activeTab == 0)
                focusLibrary?.Invoke();
            else focusRecent?.Invoke();
        }

        void SwitchTab(int next, bool keepFocusInTabs)
        {
            if (activeTab == next)
                return;

            activeTab = next;
            libraryNav.HomeOnLibraryTab = activeTab == 0;

            if (keepFocusInTabs)
            {
                var tabTarget = activeTab == 0 ? libraryTabBtn : recentTabBtn;

                if (tabTarget != default && ui.Focus.IsKeyboardNavigation)
                    ui.Focus.Focus(tabTarget, true);
            }
            else FocusActiveTab();
        }

        Vec2 CardSize()
        {
            var area = ui.Default.Size;
            float w = area.X > 0f ? Math.Clamp(MathF.Round(area.X - 48f), 780f, 880f) : 860f;
            float h = area.Y > 0f ? Math.Clamp(MathF.Round(area.Y - 48f), 540f, 616f) : 600f;
            return (w, h);
        }

        Node(root, out var backdrop)
            .Mutate(s.FullBackdrop)
            .IsFocusScopeV(true)
            .OnUpdateF(() =>
            {
                if (session.CurrentPage != RombadilMenuPage.Main)
                    return;

                if (libraryNav.HomeOnLibraryTab && activeTab != 0)
                {
                    activeTab = 0;
                    FocusActiveTab();
                }

                if (ui.Input.PagePrev.WasPressed || ui.Input.PageNext.WasPressed)
                    SwitchTab(activeTab == 0 ? 1 : 0, IsTabFocused());
            });
        {
            Node(backdrop, out var card)
                .Mutate(s.Panel)
                .SizeRelativeV((0, 0))
                .SizeF(CardSize);
            {
                Node(card, out var mainPage)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .InnerLayoutV(InnerLayout.VerticalList)
                    .InnerSizingV(InnerSizing.VerticalWeight)
                    .InnerSpacingV(12f)
                    .IsDisabledF(() => session.CurrentPage != RombadilMenuPage.Main)
                    .OnRefreshF(() =>
                    {
                        if (returnBtn != default && returnBtn.IsAlive && ui.Focus.IsKeyboardNavigation)
                            ui.Focus.Focus(returnBtn, true);
                        else FocusActiveTab();

                        returnBtn = default;
                    });
                {
                    Node(mainPage, out var hero)
                        .SizeWeightTypeV(SizeWeightType.Self)
                        .SizeRelativeV((1, 0))
                        .SizeV((0, 48f))
                        .InnerLayoutV(InnerLayout.HorizontalList)
                        .InnerSizingV(InnerSizing.HorizontalWeight)
                        .InnerSpacingV(12f);
                    {
                        Node(hero)
                            .SizeWeightTypeV(SizeWeightType.Self)
                            .AlignmentV(Alignment.Vertical)
                            .SizeRelativeV((0, 0))
                            .SizeV((48f, 48f))
                            .TextureV(iconTexture.Texture);

                        Node(hero, out var brandCol)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .InnerLayoutV(InnerLayout.VerticalList)
                            .InnerSpacingV(0f);
                        {
                            Node(brandCol)
                                .Mutate(s.Title)
                                .SizeV((0, 28f))
                                .FontSizeV(24)
                                .TextV("ROMBADIL");

                            Node(brandCol)
                                .Mutate(s.SectionHeader)
                                .SizeRelativeV((1, 0))
                                .SizeTextRelativeV((0, 0))
                                .SizeV((0, 18f))
                                .FontSizeV(13)
                                .TextF(() => activeTab == 0 ? libraryStatus() : recentStatus());
                        }

                        Node(hero, out var navRow)
                            .SizeWeightTypeV(SizeWeightType.Self)
                            .AlignmentV(Alignment.Vertical)
                            .SizeRelativeV((0, 0))
                            .SizeInnerSumRelativeV((1, 0))
                            .SizeV((0, RombadilTheme.TabHeight))
                            .InnerLayoutV(InnerLayout.HorizontalList)
                            .InnerSizingV(InnerSizing.None)
                            .InnerSpacingV(6f);
                        {
                            Node(navRow, out libraryTabBtn)
                                .Mutate(n => s.Tab(n, () => activeTab == 0))
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Library")
                                .OnClickF(() => SwitchTab(0, true));

                            Node(navRow, out recentTabBtn)
                                .Mutate(n => s.Tab(n, () => activeTab == 1))
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Recent")
                                .OnClickF(() => SwitchTab(1, true));

                            Node(navRow)
                                .SizeWeightTypeV(SizeWeightType.Self)
                                .AlignmentV(Alignment.Vertical)
                                .SizeRelativeV((0, 0))
                                .SizeV((2f, 22f))
                                .MarginV((4f, 0, 4f, 0))
                                .ColorV(RombadilTheme.DividerLine);

                            Node(navRow, out sourcesBtn)
                                .Mutate(s.CompactButton)
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Sources")
                                .OnClickF(() =>
                                {
                                    returnBtn = sourcesBtn;
                                    session.OpenSources();
                                });

                            Node(navRow, out controlsBtn)
                                .Mutate(s.CompactButton)
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Controls")
                                .OnClickF(() =>
                                {
                                    returnBtn = controlsBtn;
                                    session.SetPage(RombadilMenuPage.Controls);
                                });

                            Node(navRow, out settingsBtn)
                                .Mutate(s.CompactButton)
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Settings")
                                .OnClickF(() =>
                                {
                                    returnBtn = settingsBtn;
                                    session.SetPage(RombadilMenuPage.Settings);
                                });

                            Node(navRow)
                                .Mutate(s.CompactButton)
                                .TextPaddingV((12f, 0, 12f, 0))
                                .TextV("Quit")
                                .OnClickF(session.Quit);
                        }
                    }

                    Node(mainPage)
                        .Mutate(s.Divider);

                    Node(mainPage, out var errBanner)
                        .Mutate(s.ErrorBanner)
                        .IsDisabledF(() => !osd.HasErrorBanner);
                    {
                        Node(errBanner)
                            .Mutate(s.BoldBodyText)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .FontSizeV(RombadilTheme.PillTextSize)
                            .TextColorV(RombadilTheme.TextPrimary)
                            .TextF(() => osd.ErrorBanner);

                        Node(errBanner)
                            .Mutate(s.CompactButton)
                            .AlignmentV(Alignment.Vertical)
                            .SizeV((0, 32f))
                            .TextV("Dismiss")
                            .OnClickF(osd.ClearErrorBanner);
                    }

                    Node(mainPage, out var libraryTab)
                        .SizeWeightV(1f)
                        .SizeRelativeV((1, 0))
                        .IsDisabledF(() => activeTab != 0);
                    {
                        focusLibrary = libraryView.Create(
                            libraryTab,
                            () => session.CurrentPage == RombadilMenuPage.Main && activeTab == 0,
                            triggerBtn =>
                            {
                                returnBtn = triggerBtn;
                                session.OpenSources();
                            },
                            out libraryStatus,
                            out refreshLibrary);
                    }

                    Node(mainPage, out var recentTab)
                        .SizeWeightV(1f)
                        .SizeRelativeV((1, 0))
                        .IsDisabledF(() => activeTab != 1);
                    {
                        focusRecent = recentView.Create(
                            recentTab,
                            () => session.CurrentPage == RombadilMenuPage.Main && activeTab == 1,
                            controlsBtn,
                            out recentStatus);
                    }
                }

                Node(card, out var sourcesSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != RombadilMenuPage.Sources);
                {
                    refreshSources = sourcesMenu.Create(
                        sourcesSlot,
                        () => session.CurrentPage == RombadilMenuPage.Sources,
                        () => session.SetPage(RombadilMenuPage.Main),
                        () =>
                        {
                            returnBtn = default;
                            SwitchTab(0, false);
                            session.SetPage(RombadilMenuPage.Main);
                        });
                }

                Node(card, out var controlsSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != RombadilMenuPage.Controls);
                {
                    controlsMenu.Create(
                        controlsSlot,
                        () => session.CurrentPage == RombadilMenuPage.Controls,
                        () => session.SetPage(RombadilMenuPage.Main));
                }

                Node(card, out var settingsSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != RombadilMenuPage.Settings);
                {
                    settingsMenu.Create(
                        settingsSlot,
                        () => session.CurrentPage == RombadilMenuPage.Settings,
                        () => session.SetPage(RombadilMenuPage.Main));
                }

                Node(card)
                    .Mutate(s.LegendBar)
                    .TextF(() => session.CurrentPage switch
                    {
                        RombadilMenuPage.Sources => prompts.SourcesLegend(),
                        RombadilMenuPage.Controls => prompts.ControlsLegend(),
                        RombadilMenuPage.Settings => prompts.SettingsLegend(),
                        _ => prompts.HomeLegend(),
                    });
            }

            osdMenu.Create(backdrop);
        }

        return () =>
        {
            if (session.CurrentPage == RombadilMenuPage.Sources)
                refreshSources();
            else if (session.CurrentPage == RombadilMenuPage.Main && activeTab == 0)
                refreshLibrary();
        };
    }
}
