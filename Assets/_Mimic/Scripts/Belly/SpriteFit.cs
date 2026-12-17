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

    // A sliced sprite with no margin, pivoted on its middle (the skin's jelly pieces, Ui/Skin): sized to w x h logical
    // px, its top-left corner on (left, top).
    public static void Box(SpriteRenderer sr, float left, float top, float w, float h)
    {
        sr.size = new Vector2(LogicalFrame.Units(w), LogicalFrame.Units(h));
        sr.transform.localPosition = LogicalFrame.ToWorld(left + w / 2f, top + h / 2f);
    }

    // A horizontally sliced sprite centred on its pivot (ribbons): only the width changes.
    public static void Width(SpriteRenderer sr, float w) => sr.size = new Vector2(LogicalFrame.Units(w), sr.size.y);

    // Slime/tray_panel.png is its own frame (no margin round it), pivoted on its top centre: the shelf, the loot tray
    // and the stats strip are that sprite 9-sliced to their frames. The sliced board is sized to a w x h frame,
    // centred on x, its top on `top`.
    public static void Board(SpriteRenderer sr, float x, float top, float w, float h)
    {
        sr.size = new Vector2(LogicalFrame.Units(w), LogicalFrame.Units(h));
        sr.transform.localPosition = LogicalFrame.ToWorld(x, top);
    }
}
