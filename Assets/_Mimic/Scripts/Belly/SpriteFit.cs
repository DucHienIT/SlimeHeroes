using UnityEngine;

// Places sliced sprites by their content rect in logical px. The baked panels, slots and tags keep a margin
// (shadow, glow) around the content and put the pivot on the content's top-left corner, so the margin is
// read off the pivot and the sprite is grown by it on every side.
public static class SpriteFit
{
    public static void ContentRect(SpriteRenderer sr, float left, float top, float w, float h)
    {
        var s = sr.sprite;
        float ppu = s.pixelsPerUnit;
        float mx = s.pivot.x / ppu, my = (s.rect.height - s.pivot.y) / ppu;
        float width = LogicalFrame.Units(w) + 2f * mx, height = LogicalFrame.Units(h) + 2f * my;
        sr.size = new Vector2(width, height);
        float nx = s.pivot.x / s.rect.width, ny = s.pivot.y / s.rect.height;
        var corner = LogicalFrame.ToWorld(left, top) + new Vector3(-mx, my, 0f);
        sr.transform.localPosition = corner + new Vector3(nx * width, -(1f - ny) * height, 0f);
    }

    // A horizontally sliced sprite centred on its pivot (ribbons): only the width changes.
    public static void Width(SpriteRenderer sr, float w) => sr.size = new Vector2(LogicalFrame.Units(w), sr.size.y);

    // Mimic/tray.png's frame as baked (jobs_mimic.js): the shelf and the loot tray are that sprite 9-sliced to their
    // frames.
    public const float BoardFrameWidth = 680f;
    public const float BoardFrameHeight = 154f;

    // The sliced board grown (or shrunk) to a w x h frame, centred on x, the frame's top on `top`. It keeps the baked
    // margins round its frame, so it grows by what the frame adds. Its pivot (the baked frame's top centre) stays at
    // the same share of the height, so the grown frame's top sits higher above it: the board moves down as much.
    public static void Board(SpriteRenderer sr, float x, float top, float w, float h)
    {
        var s = sr.sprite;
        var grow = new Vector2(LogicalFrame.Units(w - BoardFrameWidth), LogicalFrame.Units(h - BoardFrameHeight));
        sr.size = s.rect.size / s.pixelsPerUnit + grow;
        float rise = (1f - s.pivot.y / s.rect.height) * grow.y;
        sr.transform.localPosition = LogicalFrame.ToWorld(x, top) - new Vector3(0f, rise, 0f);
    }
}
