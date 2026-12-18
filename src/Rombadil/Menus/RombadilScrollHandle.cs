namespace Rombadil;

/// <summary>Tracks vertical scroll offset, wheel/drag input, and automatic focus tracking for couch-scrollable lists.</summary>
public class RombadilScrollHandle
{
    private EntMut viewport;
    private EntMut content;
    private EntMut lastFocused;
    private float offset;
    private float dragGrabY;
    private bool dragging;

    public float Offset
    {
        get => offset;
        set => offset = Math.Clamp(value, 0f, Maximum);
    }

    public bool IsDragging => dragging;

    public float Maximum =>
        viewport != default && content != default
            ? MathF.Max(0f, content.SizeR.Y - viewport.SizeR.Y)
            : 0f;

    public bool HasOverflow => Maximum > 0.5f;

    public void Bind(EntMut viewportNode, EntMut contentNode)
    {
        viewport = viewportNode;
        content = contentNode;
    }

    public void Reset()
    {
        offset = 0f;
        dragging = false;
        lastFocused = default;
    }

    public void Clamp() => offset = Math.Clamp(offset, 0f, Maximum);

    public void Step(float wheelY, float stepSize)
    {
        var max = Maximum;

        if (max <= 0f || wheelY == 0f)
            return;

        var next = offset - wheelY * stepSize;
        offset = Math.Clamp(next, 0f, max);
    }

    public void BeginDrag(float localMouseY, float trackHeight, float thumbTop, float thumbHeight)
    {
        if (Maximum <= 0f)
            return;

        dragging = true;

        if (localMouseY >= thumbTop && localMouseY <= thumbTop + thumbHeight)
        {
            dragGrabY = localMouseY - thumbTop;
            return;
        }

        dragGrabY = thumbHeight * 0.5f;
        UpdateDrag(localMouseY, trackHeight, thumbHeight);
    }

    public void UpdateDrag(float localMouseY, float trackHeight, float thumbHeight)
    {
        if (!dragging)
            return;

        var travel = MathF.Max(1f, trackHeight - thumbHeight);
        var ratio = Math.Clamp((localMouseY - dragGrabY) / travel, 0f, 1f);
        offset = ratio * Maximum;
    }

    public void EndDrag() => dragging = false;

    public void EnsureFocusedVisible(EntMut child)
    {
        if (child == lastFocused)
            return;

        lastFocused = child;

        if (viewport == default || !HasOverflow)
            return;

        var relTop = child.PositionR.Y - viewport.PositionR.Y;
        var relBot = relTop + child.SizeR.Y;

        if (relTop < -0.5f)
            offset = Math.Clamp(offset + relTop - 4f, 0f, Maximum);
        else if (relBot > viewport.SizeR.Y + 0.5f)
            offset = Math.Clamp(offset + (relBot - viewport.SizeR.Y) + 4f, 0f, Maximum);
    }
}
