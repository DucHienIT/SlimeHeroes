using UnityEngine;
using UnityEngine.UI;

// An item drawn the way the menu shows it (demo Menu.itemArt): its block, turned wide side up, with its
// picture over it; or its shadow when not owned yet. Each sprite is baked once (BellyArt: the picture at the
// item's rotation 0, the block in its shape's canonical turn), so each Image is centred and turned on its own,
// with its sides swapped on a quarter turn; both preserve aspect over the same rect, so they line up.
public class ItemArt : MonoBehaviour
{
    [SerializeField] private Image _block;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _unknownMark;
    [Header("Look")]
    [SerializeField] private Color _knownTint;
    [SerializeField] private Color _shadowTint;

    public void Set(UiContext ctx, ItemDef def, bool known) => Set(ctx.Art, def, known);

    // The HUD has no UiContext (HudNewItem): the art table itself.
    public void Set(UiArt uiArt, ItemDef def, bool known)
    {
        int w = 0, h = 0;
        foreach (var c in def.Shape)
        {
            if (c.X + 1 > w) w = c.X + 1;
            if (c.Y + 1 > h) h = c.Y + 1;
        }
        int rot = h > w ? 1 : 0;
        var art = uiArt.Item(def.Id);
        _block.sprite = art.Block;
        _icon.sprite = art.Picture;
        Turn(_block, art.Turn + rot);
        Turn(_icon, rot);
        _block.color = known ? _knownTint : _shadowTint;
        _icon.color = known ? _knownTint : _shadowTint;
        if (_unknownMark != null) _unknownMark.SetActive(!known);
    }

    private void Turn(Image image, int turns)
    {
        var size = ((RectTransform)transform).rect.size;
        var rt = image.rectTransform;
        rt.sizeDelta = (turns & 1) == 1 ? new Vector2(size.y, size.x) : size;
        rt.localRotation = BellyArt.ItemLayers.Quarter(turns);
    }
}
