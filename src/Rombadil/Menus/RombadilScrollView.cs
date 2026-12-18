namespace Rombadil;

/// <summary>Auto-hiding, focus-following vertical scroll view styled with the Rombadil NES theme.</summary>
[Root]
public class RombadilScrollView(RootMouse mouse, RootUi ui, RootSprites sprites)
{
    private const float TrackWidth = 10f;
    private const float TrackGap = 8f;
    private const float MinThumbHeight = 28f;

    public RombadilScrollHandle Create(
        EntMut parent,
        float stepSize,
        Func<bool> isInteractive,
        out EntMut container,
        out EntMut content)
    {
        RombadilScrollHandle handle = new();

        Node(parent, out var split)
            .SizeWeightV(1f)
            .SizeRelativeV((1, 0))
            .InnerLayoutV(InnerLayout.HorizontalList)
            .InnerSizingV(InnerSizing.HorizontalWeight)
            .InnerSpacingF(() => handle.HasOverflow ? TrackGap : 0f);
        {
            Node(split, out var viewport)
                .SizeWeightV(1f)
                .SizeRelativeV((0, 1))
                .InnerLayoutV(InnerLayout.VerticalList)
                .InnerSizingV(InnerSizing.None)
                .InnerScrollOffsetF(() => (0f, -MathF.Round(handle.Offset)))
                .IsScrollableF(() => handle.HasOverflow && isInteractive())
                .OnScrollF(wheel =>
                {
                    if (isInteractive())
                        handle.Step(wheel.Y, stepSize);
                })
                .OnUpdateF(handle.Clamp);
            {
                Node(viewport, out var contentNode)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeInnerSumRelativeV((0, 1))
                    .InnerLayoutV(InnerLayout.VerticalList)
                    .InnerSizingV(InnerSizing.None);

                handle.Bind(viewport, contentNode);
                content = contentNode;
            }

            Node(split, out var track)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((0, 1))
                .SizeF(() => handle.HasOverflow ? (TrackWidth, 0f) : (0f, 0f))
                .IsSelectableF(() => handle.HasOverflow && isInteractive())
                .IsScrollableF(() => handle.HasOverflow && isInteractive())
                .CursorF(() => handle.HasOverflow && isInteractive() ? CursorShape.Hand : CursorShape.Default)
                .OnScrollF(wheel =>
                {
                    if (isInteractive())
                        handle.Step(wheel.Y, stepSize);
                })
                .OnPressF(() =>
                {
                    if (!handle.HasOverflow || !isInteractive())
                        return;

                    var localY = ui.Mouse.Position.Y - track.PositionR.Y;
                    GetThumbMetrics(track, handle, out var thumbTop, out var thumbH);
                    handle.BeginDrag(localY, track.SizeR.Y, thumbTop, thumbH);
                })
                .OnUpdateF(() => UpdateTrackDrag(track, handle, isInteractive))
                .OnDrawF(() => DrawTrack(track, handle, isInteractive()));
        }

        container = split;
        return handle;
    }

    private void UpdateTrackDrag(EntMut track, RombadilScrollHandle handle, Func<bool> isInteractive)
    {
        if (!handle.IsDragging)
            return;

        if (!isInteractive() || !mouse.IsButtonDown(MouseButton.Left))
        {
            handle.EndDrag();
            return;
        }

        var localY = ui.Mouse.Position.Y - track.PositionR.Y;
        GetThumbMetrics(track, handle, out _, out var thumbH);
        handle.UpdateDrag(localY, track.SizeR.Y, thumbH);
    }

    private void DrawTrack(EntMut track, RombadilScrollHandle handle, bool interactive)
    {
        if (!handle.HasOverflow)
            return;

        var x = MathF.Round(track.PositionR.X);
        var y = MathF.Round(track.PositionR.Y);
        var w = MathF.Round(track.SizeR.X);
        var h = MathF.Round(track.SizeR.Y);

        if (w < 6f || h < 20f)
            return;

        var b = sprites.Batch;
        b.Draw((x, y), (w, h), RombadilTheme.PanelWell);
        RombadilDraw.Stroke(b, x, y, w, h, 1f, RombadilTheme.PanelInnerLine);

        GetThumbMetrics(track, handle, out var thumbTop, out var thumbH);
        var ty = MathF.Round(y + thumbTop);
        var th = MathF.Max(MinThumbHeight, MathF.Round(thumbH));

        if (ty + th > y + h - 1f)
            th = MathF.Max(10f, y + h - 1f - ty);

        var fill = handle.IsDragging ? RombadilTheme.Gold
            : (track.IsHoveredR && interactive ? RombadilTheme.JacketBright : RombadilTheme.SurfaceBorder);
        b.Draw((x + 2f, ty), (w - 4f, th), fill);
    }

    private static void GetThumbMetrics(EntMut track, RombadilScrollHandle handle, out float top, out float height)
    {
        var trackH = MathF.Max(1f, track.SizeR.Y - 4f);
        var max = handle.Maximum;
        var viewH = MathF.Max(1f, track.SizeR.Y);
        var totalH = viewH + max;
        height = totalH > 0f ? Math.Clamp(trackH * (viewH / totalH), MinThumbHeight, trackH) : trackH;
        var travel = MathF.Max(0f, trackH - height);
        top = 2f + (max > 0f ? handle.Offset / max * travel : 0f);
    }
}
