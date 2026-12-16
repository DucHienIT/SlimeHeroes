using UnityEngine;
using UnityEngine.UI;

// A rune's picture: its tier's stone (UiArt.RuneStone) with its kind's glyph over it (UiArt.RuneGlyph), the glyph drawn
// white and tinted with the tier's glow (MimicPalette.RuneTier). The Rune page's slots and bag, and the rune popup.
public class RuneIcon : MonoBehaviour
{
    [SerializeField] private Image _stone;
    [SerializeField] private Image _glyph;

    public void Set(UiContext ctx, RuneDef def, int tier)
    {
        _stone.sprite = ctx.Art.RuneStone(tier);
        _glyph.sprite = ctx.Art.RuneGlyph(def.Id);
        _glyph.color = ctx.Palette.RuneTier(tier);
    }
}
