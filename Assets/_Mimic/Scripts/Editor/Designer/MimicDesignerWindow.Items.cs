using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

// The Design tab: the item list, the editor for one item, and its preview (art, numbers per star, where it comes
// from, its problems, Give in Play mode).
public partial class MimicDesignerWindow
{
    private const int ShapeGrid = 4;
    private const float ShapeCell = 30f;
    private const float MiniCell = 9f;

    // Shapes the bake already has block and shape sprites for (Art/Items/shape_{fp}.png).
    private static readonly (string Name, Cell[] Cells)[] ShapePresets =
    {
        ("1", new[] { new Cell(0, 0) }),
        ("1x2", new[] { new Cell(0, 0), new Cell(1, 0) }),
        ("1x3", new[] { new Cell(0, 0), new Cell(0, 1), new Cell(0, 2) }),
        ("L", new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1) }),
        ("2x2", new[] { new Cell(0, 0), new Cell(1, 0), new Cell(0, 1), new Cell(1, 1) }),
        ("T", new[] { new Cell(1, 0), new Cell(0, 1), new Cell(1, 1), new Cell(1, 2) }),
    };

    private void DrawDesignTab()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            DrawList();
            var d = Selected();
            if (d == null)
            {
                GUILayout.Label("Select an item on the left, or press New.", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            if (position.width >= WideLayout)
            {
                _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
                DrawEditor(d);
                EditorGUILayout.EndScrollView();
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(PreviewWidth)))
                {
                    _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll);
                    DrawPreview(d);
                    EditorGUILayout.EndScrollView();
                }
            }
            else
            {
                _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
                DrawPreview(d);
                DrawEditor(d);
                EditorGUILayout.EndScrollView();
            }
        }
    }

    private void DrawEditor(ItemDef d)
    {
        EditorGUIUtility.labelWidth = 160f;
        if (Section("identity", "Identity")) DrawIdentity(d);
        if (Section("shape", "Shape in the belly")) DrawShape(d);
        if (Section("act", "Act (what it does when its charge fills)")) DrawAct(d, d.Act, "Act", 0);
        if (Section("passive", "Passive (buffs the active items it touches)")) DrawPassive(d);
        if (Section("extras", "Belly extras")) DrawExtras(d);
        if (Section("spit", "Spit (dragged out of the mouth as a bomb)")) DrawSpit(d);
        if (Section("perstar", "Numbers per star")) DrawPerStar(d);
        if (Section("evos", "Evolutions")) DrawEvolutions(d);
        EditorGUILayout.Space(12f);
        EditorGUIUtility.labelWidth = 0f;
    }

    private void DrawIdentity(ItemDef d)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            string id = EditorGUILayout.DelayedTextField(new GUIContent("Id", "Key in every table and art file name (item_{id}.png). Enter to rename: "
                + "loot tables, starters and the palette follow."), d.Id);
            if (id != d.Id) _after.Add(() => RenameSelected(id));
            d.Name = Text("Name", d.Name, "Shown on cards, the belly info card and the collection.");
            d.Desc = TextArea("Description", d.Desc, "One short line, English and ASCII. The star 4 / 5 evolutions have their own.");
            DrawTags(d);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(new GUIContent("Rarity", "Starter: never on a reward card. Common / Rare / Epic set its weight on reward cards "
                    + "and in foe loot (rarer weights grow each wave, see the Drops tab)."));
                int r = GUILayout.Toolbar(Mathf.Clamp(d.Rarity, 0, 3), RarityNames);
                if (r != d.Rarity) { Record("Rarity"); d.Rarity = r; }
            }
            var chapters = new string[Mathf.Max(1, _data.Chapters.Count)];
            for (int i = 0; i < chapters.Length; i++) chapters[i] = _data.ChapterLabel(i);
            int ch = EditorGUILayout.Popup(new GUIContent("First chapter", "The first chapter whose reward cards can offer it (and every later one)."),
                Mathf.Clamp(d.Chapter, 0, chapters.Length - 1), chapters);
            if (ch != d.Chapter) { Record("Chapter"); d.Chapter = ch; }
            DrawColour(d);
        }
    }

    // Read only: the colour the game draws the item's belly block and info card in, its type's (the first tag). A first
    // tag changed here recolours the card at once, the block only once the items are re-baked.
    private void DrawColour(ItemDef d)
    {
        var type = d.Type;
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PrefixLabel(new GUIContent("Colour", "The item's background in game (belly block and info card): the colour "
                + "of its type, its first tag in Tags order. Change the first tag to change it; the type colours are MimicPalette's."));
            var swatch = GUILayoutUtility.GetRect(40f, EditorGUIUtility.singleLineHeight, GUILayout.Width(40f));
            EditorGUI.DrawRect(swatch, _data.TypeColor(type));
            GUILayout.Label(type == ItemTags.None ? "No tag (plain tan)" : type + " (its first tag)", EditorStyles.miniLabel);
        }
        if (_data.BakedType(d.Id, out var baked) && baked != type)
            EditorGUILayout.HelpBox("The belly block is baked " + Named(baked) + ", the first tag is now " + Named(type) + ": the info card "
                + "shows " + Named(type) + ", the belly " + Named(baked) + " until the items are re-baked (see Check).", MessageType.Warning);
    }

    private static string Named(ItemTags type) => type == ItemTags.None ? "tan" : type.ToString();

    private void DrawTags(ItemDef d)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PrefixLabel(new GUIContent("Role", "The item's role (one each): its colour in game (see Colour), resonance with "
                + "touching items of the same role, a Healer's hits are holy, Treasure passives grow with Super Boost. Its status (burn, chill, "
                + "shock, poison, daze, crack) is its act's on hit. A passive limited to some roles reads these too."));
            using (new EditorGUILayout.VerticalScope())
            {
                var all = (ItemTags[])Enum.GetValues(typeof(ItemTags));
                int shown = 0;
                EditorGUILayout.BeginHorizontal();
                foreach (var t in all)
                {
                    if (t == ItemTags.None) continue;
                    if (shown > 0 && shown % 5 == 0)
                    {
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.BeginHorizontal();
                    }
                    bool on = (d.Tags & t) != 0;
                    bool now = GUILayout.Toggle(on, t.ToString(), EditorStyles.miniButton, GUILayout.MinWidth(56f));
                    if (now != on)
                    {
                        Record("Tags");
                        d.Tags = now ? d.Tags | t : d.Tags & ~t;
                    }
                    shown++;
                }
                EditorGUILayout.EndHorizontal();
            }
        }
    }

    private void DrawShape(ItemDef d)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var area = GUILayoutUtility.GetRect(ShapeGrid * ShapeCell + 4f, ShapeGrid * ShapeCell + 4f, GUILayout.ExpandWidth(false));
                DrawShapeGrid(area, d);
                GUILayout.Space(10f);
                using (new EditorGUILayout.VerticalScope())
                {
                    ShapeMath.Bounds(d.Shape, out int w, out int h);
                    string fp = d.Shape.Count > 0 ? ItemStats.CanonicalKey(d.Shape) : "-";
                    GUILayout.Label(d.Shape.Count + " cells, " + w + " x " + h + ", footprint " + fp, EditorStyles.boldLabel);
                    bool turns = d.Turns;
                    GUILayout.Label(turns ? "Click a cell to add or remove it. Rotations in the belly:"
                        : "Click a cell to add or remove it. Same from every side: it never turns in the belly.", EditorStyles.miniLabel);
                    var rot = GUILayoutUtility.GetRect(4f * (4f * MiniCell + 10f), 4f * MiniCell + 4f, GUILayout.ExpandWidth(false));
                    var turned = new List<Cell>(d.Shape.Count);
                    for (int k = 0; k < (turns ? 4 : 1); k++)
                    {
                        ShapeMath.Rotate(d.Shape, k, turned);
                        DrawMiniShape(new Rect(rot.x + k * (4f * MiniCell + 10f), rot.y, 4f * MiniCell, 4f * MiniCell), turned, _data.TypeColor(d.Type));
                    }
                    EditorGUILayout.Space(4f);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(new GUIContent("Baked shapes:", "Footprints the bake already has block and shape sprites for."), EditorStyles.miniLabel, GUILayout.Width(80f));
                        foreach (var p in ShapePresets)
                            if (GUILayout.Button(p.Name, EditorStyles.miniButton, GUILayout.Width(34f)))
                            {
                                var cells = p.Cells;
                                Edit("Shape preset", () => { d.Shape.Clear(); d.Shape.AddRange(cells); });
                            }
                    }
                    ShapeArtStatus(d, fp);
                }
            }
        }
    }

    private void ShapeArtStatus(ItemDef d, string fp)
    {
        string art = _data.ArtShape(d.Id);
        if (art == "shape_" + fp)
        {
            EditorGUILayout.LabelField("Belly art is baked for this shape.", EditorStyles.miniLabel);
            return;
        }
        if (art != null)
        {
            EditorGUILayout.HelpBox("The belly art is baked for " + art + ", the shape is now shape_" + fp + ": re-bake the items (tools/mimic/bake) "
                + "and run Tools > Mimic > Art Tables > Refresh Belly Art.", MessageType.Warning);
            return;
        }
        EditorGUILayout.HelpBox(DesignData.ShapeLayersExist(fp)
            ? "No belly art for this item yet. The shape layers exist; the item still needs its own picture baked."
            : "No belly art for this item, and no baked sprites for footprint " + fp + " yet: the bake makes them with the item.", MessageType.Info);
    }

    private void DrawShapeGrid(Rect area, ItemDef d)
    {
        var color = _data.TypeColor(d.Type);
        var e = Event.current;
        for (int y = 0; y < ShapeGrid; y++)
            for (int x = 0; x < ShapeGrid; x++)
            {
                var r = new Rect(area.x + 2f + x * ShapeCell, area.y + 2f + y * ShapeCell, ShapeCell - 2f, ShapeCell - 2f);
                bool on = ItemStats.Has(d.Shape, x, y);
                if (e.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), DesignerStyle.CellEdge);
                    EditorGUI.DrawRect(r, on ? color : DesignerStyle.EmptyCell);
                    if (on && x == 0 && y == 0) GUI.Label(r, "0", EditorStyles.centeredGreyMiniLabel);
                }
                if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
                {
                    int cx = x, cy = y;
                    if (on && d.Shape.Count == 1) ShowNotification(new GUIContent("An item needs at least one cell"));
                    else Edit("Shape", () =>
                    {
                        if (on) d.Shape.RemoveAll(c => c.X == cx && c.Y == cy);
                        else d.Shape.Add(new Cell(cx, cy));
                        ItemChecks.Normalize(d);
                    });
                    e.Use();
                }
            }
    }

    private static void DrawMiniShape(Rect r, List<Cell> cells, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        EditorGUI.DrawRect(r, DesignerStyle.EmptyCell);
        foreach (var c in cells)
        {
            if (c.X >= 4 || c.Y >= 4) continue;
            EditorGUI.DrawRect(new Rect(r.x + c.X * MiniCell + 0.5f, r.y + c.Y * MiniCell + 0.5f, MiniCell - 1f, MiniCell - 1f), color);
        }
    }

    // ---- act --------------------------------------------------------------------------------------------------

    // star 0 = the item's own act, 4 / 5 = the act an evolution replaces it with.
    private void DrawAct(ItemDef d, ActDef a, string what, int star)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            var t = (ActType)EditorGUILayout.EnumPopup(new GUIContent("Type", "What one full charge does."), a.Type);
            if (t != a.Type)
            {
                Record(what + " type");
                a.Type = t;
                if (t == ActType.None) a.Cd = 0f;
                else if (a.Cd <= 0f) a.Cd = 1f;
            }
            EditorGUILayout.LabelField(ActInfo.Describe(a.Type), DesignerStyle.MiniWrap);
            if (!a.IsActive) return;

            string powers = Join(_data.Rules.Star.Power, 1);
            // At an evolution's star, a number scaled by star power says what it comes to there.
            string atStar = star > 0 ? " At star " + star + ": x" + N(StarPower(star)) + "." : "";
            if (!Typed(d, ItemStat.Cd, "Cooldown (s)", star))
                a.Cd = Float("Cooldown (s)", a.Cd, "Seconds to charge. Speed buffs and the Gut mutation shorten it.");
            if (ActInfo.HitsFoes(a.Type) && !Typed(d, ItemStat.Dmg, "Damage", star))
                a.Dmg = Float("Damage", a.Dmg, (star > 0 ? "Per hit, then x star power." : "Per hit at star 1, then x star power (" + powers + ").") + atStar);
            if (ActInfo.UsesRange(a.Type) && !Typed(d, ItemStat.Range, ActInfo.RangeLabel(a.Type), star))
                a.Range = Float(ActInfo.RangeLabel(a.Type), a.Range, a.Type == ActType.Chain ? "How far the bolt can jump to the next foe."
                    : ActInfo.Shoots(a.Type) ? "How far up the corridor from the mouth it aims. 0 = the whole corridor ("
                        + N(_data.Rules.Layout.MouthY - _data.Rules.Layout.GateY - _data.Rules.Combat.LiveMargin) + " px)."
                    : "How far up the corridor from the mouth it reaches (the Shark mutation adds to it).");
            if (a.Type == ActType.Throw || a.Type == ActType.Cleave || a.Type == ActType.Snipe || a.Type == ActType.Fireball || a.Type == ActType.Bomb)
            {
                int shots = EditorGUILayout.IntField(new GUIContent("Shots", "Targets per charge from star 1 (0 = 1); an evolution's Shots raise it."), a.Shots);
                if (shots != a.Shots) { Record("Shots"); a.Shots = Mathf.Max(0, shots); }
            }
            if (ActInfo.UsesSplash(a.Type) && !Typed(d, ItemStat.Splash, "Splash %", star))
                a.Splash = Percent("Splash", a.Splash, "Share of the damage every other foe within the splash radius takes.");
            if (ActInfo.UsesRadius(a.Type) && !Typed(d, ItemStat.Radius, ActInfo.RadiusLabel(a.Type), star))
                a.R = Float(ActInfo.RadiusLabel(a.Type), a.R, a.Type == ActType.Fireball ? "Grows by " + Pct(_data.Rules.Combat.FireballStarGrow)
                    + " per star above 1." : "Logical px (the screen is 720 wide).");
            if (ActInfo.UsesWidth(a.Type) && !Typed(d, ItemStat.Width, "Spear width (px)", star))
                a.Width = Float("Spear width (px)", a.Width, "A foe is hit when the spear passes within its radius + half this.");
            if (ActInfo.UsesJumps(a.Type) && !Typed(d, ItemStat.Jumps, "Jumps", star))
                a.Jumps = Int("Jumps at star 1", a.Jumps, "Foes hit per charge; one more per star above 1.");
            if (ActInfo.UsesAmount(a.Type) && !Typed(d, ItemStat.Amount, a.Type == ActType.Heal ? "Heal" : "Shield", star))
                a.Amount = Float(a.Type == ActType.Heal ? "Heal" : "Shield", a.Amount, (star > 0 ? "Per charge, then x star power."
                    : "Per charge at star 1, then x star power (" + powers + ").") + atStar);
            if (ActInfo.UsesCleanse(a.Type)) a.Cleanse = Toggle("Cleanse touching items", a.Cleanse, "Each heal also clears stone and plague from the items it touches.");
            if (ActInfo.CarriesOnHit(a.Type))
            {
                if (a.Type == ActType.Chain) EditorGUILayout.LabelField("Armor", "always ignored by a chain bolt", EditorStyles.miniLabel);
                else a.ArmorBreak = Toggle("Ignores armor", a.ArmorBreak, "Hits skip the foe's armor.");
                DrawOnHit(a.OnHit, what + " on hit", d, star);
            }
            if (a.Type == ActType.Fireball || a.Type == ActType.Chain || a.Magic)
                a.Magic = Toggle("Magic (label only)", a.Magic, "No rule reads it in the port: fireball and chain ignore armor anyway.");
        }
    }

    // d null = an evolution effect's on-hit (never typed per star); star 0 = the item's own act.
    private void DrawOnHit(OnHitDef o, string what, ItemDef d = null, int star = 0)
    {
        EditorGUILayout.LabelField("On hit", FxField.OnHitText(o), EditorStyles.miniBoldLabel);
        EditorGUI.indentLevel++;
        if (IsTyped(d, ItemStat.SlowPct) || IsTyped(d, ItemStat.SlowDur))
        {
            if (!Typed(d, ItemStat.SlowPct, "Chill %", star)) o.SlowPct = Percent("Chill", o.SlowPct, "Speed taken off the foe.");
            if (!Typed(d, ItemStat.SlowDur, "Chill for (s)", star)) o.SlowDur = Float("Chill for (s)", o.SlowDur, "0 = no chill.");
        }
        else
            using (new EditorGUILayout.HorizontalScope())
            {
                o.SlowPct = Percent("Chill", o.SlowPct, "Speed taken off the foe; Combat.ChillToFreeze chills in a row freeze it.");
                o.SlowDur = Float("for (s)", o.SlowDur, "0 = no chill.", 50f);
            }
        if (!Typed(d, ItemStat.Stun, "Daze (s)", star)) o.Stun = Float("Daze (s)", o.Stun, "The foe stops for this long. 0 = none.");
        if (IsTyped(d, ItemStat.BurnDps) || IsTyped(d, ItemStat.BurnDur))
        {
            if (!Typed(d, ItemStat.BurnDps, "Burn per s", star)) o.BurnDps = Float("Burn per s", o.BurnDps, "Damage per second while it burns.");
            if (!Typed(d, ItemStat.BurnDur, "Burn for (s)", star)) o.BurnDur = Float("Burn for (s)", o.BurnDur, "0 = no burn.");
        }
        else
            using (new EditorGUILayout.HorizontalScope())
            {
                o.BurnDps = Float("Burn per s", o.BurnDps, "Damage per second while it burns; spreads when the foe dies.");
                o.BurnDur = Float("for (s)", o.BurnDur, "0 = no burn.", 50f);
            }
        if (IsTyped(d, ItemStat.PoisonDps) || IsTyped(d, ItemStat.PoisonDur))
        {
            if (!Typed(d, ItemStat.PoisonDps, "Poison per s", star)) o.PoisonDps = Float("Poison per s", o.PoisonDps, "Damage per second per stack.");
            if (!Typed(d, ItemStat.PoisonDur, "Poison for (s)", star)) o.PoisonDur = Float("Poison for (s)", o.PoisonDur, "0 = no poison.");
        }
        else
            using (new EditorGUILayout.HorizontalScope())
            {
                o.PoisonDps = Float("Poison per s", o.PoisonDps, "Damage per second per stack; stacks up to Combat.PoisonMaxStacks.");
                o.PoisonDur = Float("for (s)", o.PoisonDur, "0 = no poison.", 50f);
            }
        if (!Typed(d, ItemStat.Shock, "Shock (s)", star)) o.Shock = Float("Shock (s)", o.Shock, "The foe takes Combat.ShockMul more from every hit. 0 = none.");
        if (!Typed(d, ItemStat.Shred, "Crack armor", star)) o.Shred = Float("Crack armor", o.Shred, "Armor taken off the foe for good on every hit.");
        EditorGUI.indentLevel--;
    }

    // ---- numbers per star -------------------------------------------------------------------------------------

    private const float PerStarLabel = 140f;
    private const float PerStarCell = 62f;

    private static bool IsTyped(ItemDef d, ItemStat stat) => d != null && d.PerStarRow(stat) != null;

    // A field whose number is typed per star shows those numbers instead (star 0: every star; else that star's), and
    // returns true so the caller skips the field.
    private bool Typed(ItemDef d, ItemStat stat, string label, int star)
    {
        if (!IsTyped(d, stat)) return false;
        var info = StatInfo.Of(stat);
        var r = _data.Rules;
        string text;
        if (star > 0) text = info.Format(d.At(stat, star, r));
        else
        {
            var parts = new List<string>();
            for (int s = 1; s <= r.Star.Max; s++) parts.Add(info.Reads(d, s) ? info.Format(d.At(stat, s, r)) : "-");
            text = string.Join("  /  ", parts);
        }
        EditorGUILayout.LabelField(new GUIContent(label, "Typed per star in Numbers per star: untick its row there to edit this field again."),
            new GUIContent(text + "   (per star)"));
        return true;
    }

    // Every number the item has at each star. A ticked row is typed by hand, star by star, and nothing multiplies it; an
    // unticked one shows what the fields above make of it with the star rules.
    private void DrawPerStar(ItemDef d)
    {
        var r = _data.Rules;
        int max = r.Star.Max;
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(20f);
                GUILayout.Label("", GUILayout.Width(PerStarLabel));
                for (int s = 1; s <= max; s++) GUILayout.Label("*" + s, DesignerStyle.Centre, GUILayout.Width(PerStarCell));
            }
            var hidden = new List<StatInfo>();
            foreach (var info in StatInfo.All)
            {
                var row = d.PerStarRow(info.Stat);
                if (row == null && !Listed(d, info, max))
                {
                    if (info.ReadsAny(d, max)) hidden.Add(info);
                    continue;
                }
                DrawPerStarRow(d, info, row, max);
            }
            if (hidden.Count > 0)
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(20f);
                    if (GUILayout.Button(new GUIContent("Type another number per star...", "Numbers this item reads that are 0 at every star today."),
                            EditorStyles.popup, GUILayout.Width(PerStarLabel + 3f * PerStarCell)))
                    {
                        // The menu answers after this GUI pass (maybe after an undo): find the item again by id.
                        string id = d.Id;
                        var menu = new GenericMenu();
                        foreach (var info in hidden)
                        {
                            var stat = info.Stat;
                            menu.AddItem(new GUIContent(info.Label), false, () => Edit("Type " + StatInfo.Of(stat).Label + " per star", () =>
                            {
                                int i = _data.IndexOf(id);
                                if (i >= 0) TypePerStar(_data.Items[i], stat, true);
                            }));
                        }
                        menu.ShowAsContext();
                    }
                }
            GUILayout.Label("Tick a row to type its number at each star: the game uses it as it is, no star power or multiplier on top ("
                + "mutations, touching items and evolution effects still add theirs). It starts from today's numbers. Untick it to go back to the "
                + "fields above x the star rules (grey): star 1 and an evolution's own act keep the number typed for them.", DesignerStyle.MiniWrap);
        }
    }

    // Read by some star and not 0 at one of them (or one of the numbers every item of that kind shows).
    private bool Listed(ItemDef d, StatInfo info, int max)
    {
        for (int s = 1; s <= max; s++)
            if (info.Reads(d, s) && (info.Core || d.Formula(info.Stat, s, _data.Rules) != 0f)) return true;
        return false;
    }

    private void DrawPerStarRow(ItemDef d, StatInfo info, StarValuesDef row, int max)
    {
        var r = _data.Rules;
        using (new EditorGUILayout.HorizontalScope())
        {
            bool on = row != null;
            bool now = EditorGUILayout.Toggle(on, GUILayout.Width(16f));
            if (now != on)
            {
                var stat = info.Stat;
                _after.Add(() => Edit((now ? "Type " : "Formula for ") + info.Label, () => TypePerStar(d, stat, now)));
            }
            GUILayout.Space(2f);
            GUILayout.Label(new GUIContent(info.Label + (info.Percent ? " %" : ""), info.Help), on ? EditorStyles.boldLabel : EditorStyles.label,
                GUILayout.Width(PerStarLabel));
            for (int s = 1; s <= max; s++)
            {
                if (!info.Reads(d, s))
                {
                    GUILayout.Label(new GUIContent("-", "Star " + s + " does not read it."), DesignerStyle.Cell, GUILayout.Width(PerStarCell));
                    continue;
                }
                if (!on || s > row.Values.Count)
                {
                    using (new EditorGUI.DisabledScope(true))
                        GUILayout.Label(info.Format(d.At(info.Stat, s, r)), DesignerStyle.Cell, GUILayout.Width(PerStarCell));
                    continue;
                }
                EditorGUI.BeginChangeCheck();
                float shown = info.Percent ? row.Values[s - 1] * 100f : row.Values[s - 1];
                float v = EditorGUILayout.FloatField(shown, GUILayout.Width(PerStarCell));
                if (!EditorGUI.EndChangeCheck()) continue;
                Record(info.Label + " at star " + s);
                v = Mathf.Max(0f, info.Percent ? v / 100f : v);
                row.Values[s - 1] = info.Whole ? Mathf.Round(v) : v;
            }
        }
    }

    // On: a row with every star's number as it is now. Off: the row goes and the fields take back what they can (star
    // 1 into the item's own field, an evolution's star into its own act); the other stars follow the star rules again.
    private void TypePerStar(ItemDef d, ItemStat stat, bool on)
    {
        var r = _data.Rules;
        var row = d.PerStarRow(stat);
        if (on)
        {
            if (row != null) return;
            row = new StarValuesDef { Stat = stat };
            for (int s = 1; s <= r.Star.Max; s++) row.Values.Add(Round4(d.Formula(stat, s, r)));
            d.PerStar.Add(row);
            d.PerStar.Sort((a, b) => a.Stat.CompareTo(b.Stat));
            return;
        }
        if (row == null) return;
        d.PerStar.Remove(row);
        for (int s = 1; s <= row.Values.Count; s++) BackToField(d, stat, s, row.Values[s - 1]);
    }

    // Writes the number a star was typed with back into the field its formula reads, where there is one for that star.
    private void BackToField(ItemDef d, ItemStat stat, int s, float v)
    {
        var r = _data.Rules;
        var evo = d.EvoAt(s);
        var a = s == 1 ? d.Act : evo != null && evo.Act.IsActive ? evo.Act : null;
        switch (stat)
        {
            case ItemStat.Buff:
                if (s == 1 && v > 0f && StarBuff(1) > 0f) d.Passive.Val = Round4(v / StarBuff(1));
                return;
            case ItemStat.Armor:
                if (s == 1) d.Armor = v;
                return;
            case ItemStat.Spit:
                if (s == 1 && SpitMul(1) > 0f) d.Spit = Round4(v / SpitMul(1));
                return;
            case ItemStat.SpitR:
                if (s == 1) d.SpitR = v;
                return;
            case ItemStat.Booby:
                return;
            case ItemStat.Coins:
                if (s == 1) d.Coins = v;
                return;
        }
        if (a == null) return;
        switch (stat)
        {
            case ItemStat.Cd: a.Cd = v; break;
            case ItemStat.Dmg: if (StarPower(s) > 0f) a.Dmg = Round4(v / StarPower(s)); break;
            case ItemStat.Range: a.Range = v; break;
            case ItemStat.Radius: a.R = a.Type == ActType.Fireball ? Round4(v / (1f + r.Combat.FireballStarGrow * (s - 1))) : v; break;
            case ItemStat.Splash: a.Splash = v; break;
            case ItemStat.Width: a.Width = v; break;
            case ItemStat.Jumps: if (evo == null || evo.Fx.Jumps <= 0) a.Jumps = Mathf.Max(0, Mathf.RoundToInt(v) - (s - 1)); break;
            case ItemStat.Amount: if (StarPower(s) > 0f) a.Amount = Round4(v / StarPower(s)); break;
            case ItemStat.SlowPct: a.OnHit.SlowPct = v; break;
            case ItemStat.SlowDur: a.OnHit.SlowDur = v; break;
            case ItemStat.Stun: a.OnHit.Stun = v; break;
            case ItemStat.BurnDps: a.OnHit.BurnDps = v; break;
            case ItemStat.BurnDur: a.OnHit.BurnDur = v; break;
            case ItemStat.PoisonDps: a.OnHit.PoisonDps = v; break;
            case ItemStat.PoisonDur: a.OnHit.PoisonDur = v; break;
            case ItemStat.Shock: a.OnHit.Shock = v; break;
            case ItemStat.Shred: a.OnHit.Shred = v; break;
        }
    }

    private static float Round4(float v) => (float)Math.Round(v, 4);

    // ---- passive, extras, spit --------------------------------------------------------------------------------

    private void DrawPassive(ItemDef d)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            var p = d.Passive;
            bool on = p.IsPassive;
            bool now = EditorGUILayout.Toggle(new GUIContent("Buffs touching items", "A passive raises damage, speed or crits of the ACTIVE items next to it "
                + "(edges, or diagonals too with a Diagonal reach evolution), and / or infuses its status into their hits (a core)."), on);
            if (now != on)
            {
                Record("Passive");
                if (now) { p.Val = 0.2f; p.ToAll = true; }
                else { p.Val = 0f; p.ToAll = false; p.ToTag = ItemTags.None; p.PerWave = false; p.Infuse.Clear(); }
            }
            if (!p.IsPassive) return;
            int stat = EditorGUILayout.Popup(new GUIContent("Raises", "Damage multiplies the shot; Speed shortens the cooldown; Crit is a chance of a crit; "
                + "Crit damage adds to the crit multiplier."), (int)p.Stat, new[] { "Damage", "Speed", "Crit chance", "Crit damage" });
            if (stat != (int)p.Stat) { Record("Passive stat"); p.Stat = (StatKind)stat; }
            if (!Typed(d, ItemStat.Buff, "Buff %", 0))
                p.Val = Percent("Buff at star 1", p.Val, "x star buff (" + Join(_data.Rules.Star.Buff, 1) + "). 0 with no infusion turns the passive off.");
            p.PerWave = Toggle("x waves cleared", p.PerWave, "The buff is this much for every wave cleared this run (0 in wave 1): the Golden Seed.");
            EditorGUILayout.LabelField("Infuse", "the status the items it reaches add to their hits (a core)", EditorStyles.miniLabel);
            DrawOnHit(p.Infuse, "Infuse");
            p.ToAll = Toggle("Every touching item", p.ToAll, "Off: only the items with one of the tags below.");
            if (!p.ToAll)
            {
                EditorGUI.BeginChangeCheck();
                var tags = (ItemTags)EditorGUILayout.EnumFlagsField(new GUIContent("Only items tagged"), p.ToTag);
                if (EditorGUI.EndChangeCheck()) { Record("Passive tags"); p.ToTag = tags; }
            }
            if (IsTyped(d, ItemStat.Buff)) return;
            var line = new List<string>();
            for (int s = 1; s <= _data.Rules.Star.Max; s++) line.Add("*" + s + " " + Pct(d.At(ItemStat.Buff, s, _data.Rules)));
            EditorGUILayout.LabelField("Per star", string.Join("   ", line), EditorStyles.miniLabel);
        }
    }

    private void DrawExtras(ItemDef d)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            if (!Typed(d, ItemStat.Armor, "Armor", 0))
                d.Armor = Float("Armor per star", d.Armor, "Every hit on the Mimic is reduced by this x star (stoned items give none). Never below 1 damage.");
            if (!Typed(d, ItemStat.Coins, "Coins a wave", 0))
                d.Coins = Float("Coins a wave", d.Coins, "Coins at star 1 it makes after each wave cleared while it lies in the belly (the shelf's make "
                    + "none), doubled each star. A Gold item.");
            if (!Typed(d, ItemStat.Scorch, "Scorch per s", 0))
                d.Scorch = Float("Scorch per s", d.Scorch, "A melee attacker that hits you burns this much a second for Combat.ScorchDur (x star power).");
            d.Bait = Toggle("Thief bait", d.Bait, "Thieves steal bait and booby-trap items before anything else.");
            d.Booby = Toggle("Booby trap", d.Booby, "Stolen, it blows up on the thief: spit damage x star POWER in the spit radius.");
            d.Reveal = Toggle("Reveals ghosts", d.Reveal, "While it is in the belly and not stoned, ghosts can not turn invisible.");
        }
    }

    private void DrawSpit(ItemDef d)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            if (!Typed(d, ItemStat.Spit, "Spit damage", 0))
                d.Spit = Float("Spit damage", d.Spit, "Blast when spat, x spit multiplier (" + Join(_data.Rules.Spit.StarMul, 1) + "); ignores armor. "
                    + "Acid mutation adds to it. A booby trap blows up with it x star power.");
            if (!Typed(d, ItemStat.SpitR, "Spit radius (px)", 0))
                d.SpitR = Float("Spit radius (px)", d.SpitR, "Blast radius of a spat item (and of a booby trap).");
        }
    }

    // ---- evolutions -------------------------------------------------------------------------------------------

    private static EvoDef EvoAt(ItemDef d, int star)
    {
        foreach (var e in d.Evos) if (e.Star == star) return e;
        return null;
    }

    private void DrawEvolutions(ItemDef d)
    {
        var rules = _data.Rules.Star;
        for (int s = rules.EvolveAt; s <= rules.Max; s++)
        {
            int star = s;
            var e = EvoAt(d, s);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Star " + s + (e != null && !string.IsNullOrEmpty(e.Name) ? ": " + e.Name : ""), EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (e == null && GUILayout.Button("Add evolution", EditorStyles.miniButton, GUILayout.Width(100f)))
                        Edit("Add evolution", () => { d.Evos.Add(new EvoDef { Star = star, Name = d.Name + " " + star }); d.Evos.Sort((a, b) => a.Star.CompareTo(b.Star)); });
                    if (e != null && GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(64f)))
                        Edit("Remove evolution", () => d.Evos.Remove(e));
                }
                if (e == null)
                {
                    GUILayout.Label("No evolution: at star " + s + " it keeps its name and act and only gets the star's power.", EditorStyles.miniLabel);
                    continue;
                }
                e.Name = Text("Name", e.Name, "Replaces the item's name from this star on.");
                e.Desc = TextArea("Description", e.Desc, "Shown on the info card instead of the item's own description.");
                DrawEffects(d, e, star);
                bool replace = e.Act.IsActive;
                bool now = EditorGUILayout.Toggle(new GUIContent("Replaces the act", "On: this star fires its own act (copied from the item's to start with). "
                    + "Off: the item's act, with the star's power."), replace);
                if (now != replace)
                {
                    Record("Evolution act");
                    e.Act = now ? JsonUtility.FromJson<ActDef>(JsonUtility.ToJson(d.Act)) : new ActDef();
                    if (now && !e.Act.IsActive) { e.Act.Type = ActType.Throw; e.Act.Cd = 1f; }
                }
                if (e.Act.IsActive) DrawAct(d, e.Act, "Star " + s + " act", s);
            }
        }
        foreach (var e in d.Evos)
        {
            if (e.Star >= rules.EvolveAt && e.Star <= rules.Max) continue;
            var bad = e;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Evolution at star " + e.Star + " is never reached (stars " + rules.EvolveAt + "-" + rules.Max + ").", EditorStyles.miniLabel);
                if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(64f))) _after.Add(() => Edit("Remove evolution", () => d.Evos.Remove(bad)));
            }
        }
    }

    private void DrawEffects(ItemDef d, EvoDef e, int star)
    {
        var fx = e.Fx;
        EditorGUILayout.LabelField("Effects", EditorStyles.miniBoldLabel);
        EditorGUI.indentLevel++;
        int n = 0;
        foreach (var f in EvoFxFields.All)
        {
            if (!f.IsSet(fx)) continue;
            n++;
            var field = f;
            using (new EditorGUILayout.HorizontalScope())
            {
                var label = new GUIContent(f.Label, f.Help + (f.For.Length > 0 ? "\nFor: " + f.For : ""));
                switch (f.Kind)
                {
                    case FxFieldKind.Bool: EditorGUILayout.LabelField(label, new GUIContent("on")); break;
                    case FxFieldKind.Percent: f.Set(fx, Percent(label, f.Get(fx))); break;
                    case FxFieldKind.Int: f.Set(fx, Int(label, (int)f.Get(fx))); break;
                    case FxFieldKind.Float: f.Set(fx, Float(label, f.Get(fx))); break;
                    case FxFieldKind.Extra:
                        int stat = EditorGUILayout.Popup(label, (int)fx.ExtraStat, new[] { "Damage", "Speed" });
                        if (stat != (int)fx.ExtraStat) { Record("Extra buff stat"); fx.ExtraStat = (StatKind)stat; }
                        fx.ExtraVal = Percent(GUIContent.none, fx.ExtraVal, 60f);
                        break;
                    case FxFieldKind.OnHit: EditorGUILayout.LabelField(label, new GUIContent(FxField.OnHitText(f.OnHit(fx)))); break;
                }
                if (GUILayout.Button(new GUIContent("x", "Remove this effect"), EditorStyles.miniButton, GUILayout.Width(20f)))
                    Edit("Remove " + f.Label, () => field.Clear(fx));
            }
            if (f.Kind == FxFieldKind.OnHit) DrawOnHit(f.OnHit(fx), f.Label);
        }
        if (n == 0) EditorGUILayout.LabelField("none: this star only renames the item (and may replace its act)", EditorStyles.miniLabel);
        EditorGUI.indentLevel--;
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Space(EditorGUIUtility.labelWidth);
            if (GUILayout.Button("Add effect...", EditorStyles.popup))
            {
                string id = d.Id;
                var menu = new GenericMenu();
                foreach (var f in EvoFxFields.All)
                {
                    var field = f;
                    var label = new GUIContent(f.Label + "   (" + f.For + ")");
                    if (f.IsSet(fx)) menu.AddDisabledItem(label, true);
                    else menu.AddItem(label, false, () => Edit("Add " + field.Label, () =>
                    {
                        int i = _data.IndexOf(id);
                        var ev = i >= 0 ? EvoAt(_data.Items[i], star) : null;
                        if (ev != null) field.Add(ev.Fx);
                    }));
                }
                menu.ShowAsContext();
            }
        }
    }

    // ---- preview ----------------------------------------------------------------------------------------------

    private void DrawPreview(ItemDef d)
    {
        int index = _data.IndexOf(d.Id);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var icon = GUILayoutUtility.GetRect(72f, 72f, GUILayout.ExpandWidth(false));
                DesignerStyle.DrawSprite(icon, _data.Icon(d.Id));
                var pic = GUILayoutUtility.GetRect(72f, 72f, GUILayout.ExpandWidth(false));
                DesignerStyle.DrawSprite(pic, _data.Picture(d.Id));
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(string.IsNullOrEmpty(d.Name) ? "(no name)" : d.Name, DesignerStyle.Title);
                    GUILayout.Label(RarityName(d.Rarity) + ", from " + _data.ChapterLabel(d.Chapter) + ", " + d.Tags, EditorStyles.miniLabel);
                    GUILayout.Label(string.IsNullOrEmpty(d.Desc) ? "" : d.Desc, DesignerStyle.MiniWrap);
                }
            }
            GUILayout.Label("Icon (menu, cards, floor) and belly picture", EditorStyles.centeredGreyMiniLabel);
        }

        DrawStarTable(d);
        DrawOrigins(d);

        DrawIssues(CheckArea.Items, index);

        EditorGUILayout.Space(6f);
        GUILayout.Label("Try it", EditorStyles.boldLabel);
        var game = RunningGame();
        bool art = _data.HasBellyArt(d.Id) && _data.Icon(d.Id) != null;
        using (new EditorGUI.DisabledScope(game == null || !art))
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("Give:", GUILayout.Width(100f));
            for (int s = 1; s <= _data.Rules.Star.Max; s++)
                if (GUILayout.Button("*" + s, EditorStyles.miniButton)) { int star = s; _after.Add(() => Give(d, star)); }
        }
        string why = !Application.isPlaying ? "Enter Play mode and start a run: field edits are live, Give puts the item on the shelf (prep) or in the belly."
            : game == null ? "Start a run (Give works in prep, fight and reward)."
            : !art ? "It has no icon or belly art yet, so the game can not draw it." : "Merge two of the same star to reach the next one.";
        GUILayout.Label(why, DesignerStyle.MiniWrap);
    }

    private void DrawStarTable(ItemDef d)
    {
        var r = _data.Rules;
        var rows = new StarStats[r.Star.Max];
        bool dmg = false, amount = false, buff = false, armor = false, coins = false, hits = false, radius = false;
        for (int s = 1; s <= r.Star.Max; s++)
        {
            var st = ItemStats.At(d, s, r);
            rows[s - 1] = st;
            dmg |= st.Dmg > 0f; amount |= st.Amount > 0f; buff |= st.Buff > 0f; armor |= st.Armor > 0f; coins |= st.Coins > 0f;
            hits |= st.Hits != 1 && st.Dmg > 0f; radius |= st.Radius > 0f && ActInfo.UsesRadius(st.Type);
        }
        var cols = new List<(string Title, float Width, Func<StarStats, string> Value)>
        {
            ("Star", 26f, s => "*" + s.Star),
            ("Name", 142f, s => s.Name),
        };
        if (dmg)
        {
            cols.Add(("Dmg", 44f, s => ItemStats.Num(s.Dmg)));
            cols.Add(("Cd", 38f, s => ItemStats.Num(s.Cd)));
            cols.Add(("DPS", 44f, s => ItemStats.Num(s.Dps)));
        }
        if (hits) cols.Add(("Foes", 38f, s => s.Hits <= 0 ? "all" : s.Hits.ToString(CultureInfo.InvariantCulture)));
        if (radius) cols.Add(("R", 34f, s => ItemStats.Num(s.Radius)));
        if (amount) { cols.Add(("Amt", 40f, s => ItemStats.Num(s.Amount))); cols.Add(("/s", 40f, s => s.Cd > 0 ? ItemStats.Num(s.Amount / s.Cd) : "-")); }
        if (buff) cols.Add(("Buff", 46f, s => ItemStats.Pct(s.Buff)));
        if (armor) cols.Add(("Armor", 44f, s => ItemStats.Num(s.Armor)));
        if (coins) cols.Add(("Coins", 44f, s => ItemStats.Num(s.Coins)));
        cols.Add(("Spit", 40f, s => ItemStats.Num(s.Spit)));

        EditorGUILayout.Space(4f);
        GUILayout.Label(new GUIContent("Per star", "Before mutations and the buffs of touching items. DPS = damage / cooldown on one foe; "
            + "Foes = distinct foes one charge can hit. Edit the numbers in Numbers per star."), EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
                foreach (var c in cols) GUILayout.Label(c.Title, EditorStyles.miniBoldLabel, GUILayout.Width(c.Width));
            foreach (var row in rows)
            {
                var rect = EditorGUILayout.BeginHorizontal();
                if (row.Evolved && Event.current.type == EventType.Repaint) EditorGUI.DrawRect(rect, DesignerStyle.RowAlt);
                foreach (var c in cols) GUILayout.Label(c.Value(row), c.Title == "Name" ? EditorStyles.label : DesignerStyle.Cell, GUILayout.Width(c.Width));
                EditorGUILayout.EndHorizontal();
            }
            foreach (var row in rows)
                if (row.Evolved && !string.IsNullOrEmpty(row.Notes))
                    GUILayout.Label("*" + row.Star + " " + row.Notes, DesignerStyle.MiniWrap);
        }
    }

    private void DrawOrigins(ItemDef d)
    {
        EditorGUILayout.Space(4f);
        GUILayout.Label("Where players get it", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            var refs = _data.References(d.Id);
            if (refs.Count == 0) GUILayout.Label("Not named anywhere else.", EditorStyles.miniLabel);
            foreach (var line in refs) GUILayout.Label(line, DesignerStyle.MiniWrap);
            if (d.Rarity > 0 && d.Chapter >= 0 && d.Chapter < _data.Chapters.Count)
            {
                var odds = new List<string>();
                foreach (int w in new[] { 1, 5, RewardWaves(d.Chapter) }) odds.Add("after wave " + w + " " + Pct0(RewardOdds(d, d.Chapter, w)));
                GUILayout.Label("New-item reward card in " + _data.ChapterLabel(d.Chapter) + ": " + string.Join(", ", odds), DesignerStyle.MiniWrap);
            }
            else if (d.Rarity == 0) GUILayout.Label("Starter rarity: never on a reward card.", EditorStyles.miniLabel);
            if (d.Rarity > 0 && d.Passive.IsPassive && !d.Passive.ToAll)
                GUILayout.Label("Boosts " + d.Passive.ToTag + " only: no card, drop or gift hands it out while the belly holds no "
                    + d.Passive.ToTag + " item (RunManager.BoostsNothing).", DesignerStyle.MiniWrap);
        }
    }

    // ---- numbers ----------------------------------------------------------------------------------------------

    private float StarBuff(int s)
    {
        var b = _data.Rules.Star.Buff;
        return s < b.Count ? b[s] : 1f;
    }

    private float StarPower(int s)
    {
        var p = _data.Rules.Star.Power;
        return s >= 0 && s < p.Count ? p[s] : 1f;
    }

    private float SpitMul(int s)
    {
        var m = _data.Rules.Spit.StarMul;
        return s >= 0 && s < m.Count ? m[s] : 1f;
    }

    // The share of new-item reward cards that show this item after `wave` waves cleared in a chapter
    // (RunManager.RollReward: rarity > 0, unlocked by that chapter, weighted by LootRules.RarityWeight at Wave + 1, and
    // Wave is already the count of cleared waves there, so after wave w the weights are those of w + 1).
    // Rewards come after every wave but the last (the last one ends the run).
    private int RewardWaves(int chapter) =>
        chapter >= 0 && chapter < _data.Chapters.Count ? Mathf.Max(1, _data.Chapters[chapter].Waves.Count - 1) : 9;

    private float RewardOdds(ItemDef d, int chapter, int wave)
    {
        if (d.Rarity <= 0 || d.Chapter > chapter) return 0f;
        var loot = _data.Rules.Loot;
        float sum = 0f;
        foreach (var x in _data.Items) if (x.Rarity > 0 && x.Chapter <= chapter) sum += loot.RarityWeight(x.Rarity, wave + 1);
        return sum > 0f ? loot.RarityWeight(d.Rarity, wave + 1) / sum : 0f;
    }

    // ---- the item list ----------------------------------------------------------------------------------------

    private ItemDef Selected()
    {
        if (_data?.Table == null) return null;
        int i = _data.IndexOf(_selectedId);
        return i >= 0 ? _data.Items[i] : null;
    }

    private bool PassesFilter(ItemDef d)
    {
        if (_rarityFilter >= 0 && d.Rarity != _rarityFilter) return false;
        if (_kindFilter == -2 && d.Act.IsActive) return false;
        if (_kindFilter >= 0 && (int)d.Act.Type != _kindFilter) return false;
        if (string.IsNullOrEmpty(_search)) return true;
        string s = _search.ToLowerInvariant();
        return (d.Id ?? "").ToLowerInvariant().Contains(s) || (d.Name ?? "").ToLowerInvariant().Contains(s)
            || d.Tags.ToString().ToLowerInvariant().Contains(s);
    }

    private void DrawList()
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
        {
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            using (new EditorGUILayout.HorizontalScope())
            {
                var rarities = new[] { "All rarities", "Starter", "Common", "Rare", "Epic" };
                _rarityFilter = EditorGUILayout.Popup(_rarityFilter + 1, rarities) - 1;
                var kinds = new List<string> { "All kinds", "No act" };
                foreach (ActType t in Enum.GetValues(typeof(ActType))) if (t != ActType.None) kinds.Add(t.ToString());
                int k = _kindFilter == -1 ? 0 : _kindFilter == -2 ? 1 : _kindFilter + 1;
                k = EditorGUILayout.Popup(k, kinds.ToArray());
                _kindFilter = k == 0 ? -1 : k == 1 ? -2 : k - 1;
            }

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUI.skin.box);
            var items = _data.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var d = items[i];
                if (!PassesFilter(d)) continue;
                var r = GUILayoutUtility.GetRect(ListWidth - 24f, RowHeight, GUILayout.ExpandWidth(true));
                DrawRow(r, d, i);
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("New", "A new item after the selected one."))) _after.Add(AddNew);
                using (new EditorGUI.DisabledScope(Selected() == null))
                {
                    if (GUILayout.Button("Duplicate")) _after.Add(DuplicateSelected);
                    if (GUILayout.Button("Delete")) _after.Add(DeleteSelected);
                    if (GUILayout.Button(new GUIContent("▲", "Move up (the order of the collection page and cheats)"), GUILayout.Width(24f)))
                        _after.Add(() => MoveRow(_data.Table, _data.Items, _data.IndexOf(_selectedId), -1));
                    if (GUILayout.Button(new GUIContent("▼", "Move down"), GUILayout.Width(24f)))
                        _after.Add(() => MoveRow(_data.Table, _data.Items, _data.IndexOf(_selectedId), 1));
                }
            }
            GUILayout.Label(items.Count + " items", EditorStyles.centeredGreyMiniLabel);
        }
    }

    private void DrawRow(Rect r, ItemDef d, int index)
    {
        bool selected = d.Id == _selectedId && _data.IndexOf(_selectedId) == index;
        if (Event.current.type == EventType.Repaint)
        {
            if (selected) EditorGUI.DrawRect(r, DesignerStyle.Selection);
            EditorGUI.DrawRect(new Rect(r.x, r.y + 2f, 4f, r.height - 4f), DesignerStyle.Rarity(d.Rarity));
        }
        DesignerStyle.DrawSprite(new Rect(r.x + 8f, r.y + 3f, 32f, 32f), _data.Icon(d.Id));
        GUI.Label(new Rect(r.x + 46f, r.y + 3f, r.width - 50f, 18f), string.IsNullOrEmpty(d.Name) ? "(no name)" : d.Name, EditorStyles.boldLabel);
        string sub = d.Id + "  " + RarityName(d.Rarity) + "  ch" + (d.Chapter + 1) + "  " + (d.Act.IsActive ? d.Act.Type.ToString() : "no act");
        GUI.Label(new Rect(r.x + 46f, r.y + 19f, r.width - 50f, 16f), sub, EditorStyles.miniLabel);
        if (HasError(CheckArea.Items, index))
            GUI.Label(new Rect(r.xMax - 22f, r.y + 3f, 20f, 20f), EditorGUIUtility.IconContent("console.erroricon.sml"));
        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
        {
            _selectedId = d.Id;
            GUIUtility.keyboardControl = 0;
            Event.current.Use();
            Repaint();
        }
    }

    private void Select(int index)
    {
        if (index < 0 || index >= _data.Items.Count) return;
        _selectedId = _data.Items[index].Id;
        _mode = Mode.Items;
        _itemTab = ItemTab.Design;
        GUIUtility.keyboardControl = 0;
    }

    private string UniqueId(string stem)
    {
        string id = stem;
        for (int n = 2; _data.IndexOf(id) >= 0; n++) id = stem + n;
        return id;
    }

    // A new item starts as Starter rarity: no reward card or foe offers it before its art is baked (see the Check tab).
    private void AddNew()
    {
        var d = new ItemDef
        {
            Id = UniqueId("new_item"),
            Name = "New Item",
            Desc = "Throws at the front foe.",
            Tags = ItemTags.Warrior,
            Rarity = 0,
            Chapter = 0,
            Shape = new List<Cell> { new Cell(0, 0) },
            Act = new ActDef { Type = ActType.Throw, Cd = 1f, Dmg = 10f },
            Spit = 20f,
            SpitR = 55f,
        };
        for (int s = _data.Rules.Star.EvolveAt; s <= _data.Rules.Star.Max; s++)
            d.Evos.Add(new EvoDef { Star = s, Name = "New Item " + s, Desc = "" });
        int at = _data.IndexOf(_selectedId);
        Edit("New item", () => _data.Items.Insert(at < 0 ? _data.Items.Count : at + 1, d));
        _selectedId = d.Id;
    }

    private void DuplicateSelected()
    {
        int i = _data.IndexOf(_selectedId);
        if (i < 0) return;
        var copy = JsonUtility.FromJson<ItemDef>(JsonUtility.ToJson(_data.Items[i]));
        copy.Id = UniqueId(copy.Id + "_copy");
        copy.Name += " Copy";
        Edit("Duplicate item", () => _data.Items.Insert(i + 1, copy));
        _selectedId = copy.Id;
    }

    private void DeleteSelected()
    {
        int i = _data.IndexOf(_selectedId);
        if (i < 0) return;
        var d = _data.Items[i];
        var refs = _data.References(d.Id);
        string msg = "Delete '" + d.Name + "' (" + d.Id + ")?";
        if (refs.Count > 0) msg += "\n\nThese references are removed with it:\n- " + string.Join("\n- ", refs);
        if (DesignData.CodeIds.ContainsKey(d.Id)) msg += "\n\nThe code needs this id: the game will throw without it.";
        msg += "\n\nIts art files stay on disk. Ctrl+Z puts everything back.";
        if (!EditorUtility.DisplayDialog("Delete item", msg, "Delete", "Cancel")) return;
        _data.Delete(i);
        _issuesDirty = true;
        _selectedId = _data.Items.Count > 0 ? _data.Items[Mathf.Clamp(i, 0, _data.Items.Count - 1)].Id : null;
    }

    private void RenameSelected(string to)
    {
        var d = Selected();
        if (d == null || to == d.Id) return;
        to = (to ?? "").Trim();
        if (to.Length == 0) { ShowNotification(new GUIContent("An id can not be empty")); return; }
        if (_data.IndexOf(to) >= 0) { ShowNotification(new GUIContent("'" + to + "' is taken")); return; }
        string from = d.Id;
        var refs = _data.References(from);
        string msg = "Rename '" + from + "' to '" + to + "'?\n\n";
        msg += refs.Count > 0 ? "These follow the new id:\n- " + string.Join("\n- ", refs) + "\n- its palette colour\n\n" : "Its palette colour follows the new id.\n\n";
        if (DesignData.CodeIds.ContainsKey(from)) msg += "WARNING: the code names '" + from + "' and will not find it any more.\n\n";
        msg += "Art is named by file and does NOT follow: item_" + from + ".png and item_" + from + "_art.png need a re-bake or a rename, "
            + "then Build Catalogs and Refresh Belly Art.";
        if (!EditorUtility.DisplayDialog("Rename item id", msg, "Rename", "Cancel")) return;
        _data.Rename(from, to);
        _selectedId = to;
        _issuesDirty = true;
    }

    // ---- Play mode --------------------------------------------------------------------------------------------

    private static MimicGameManager RunningGame()
    {
        if (!Application.isPlaying) return null;
        var g = FindFirstObjectByType<MimicGameManager>();
        return g != null && g.Run != null && g.Phase != RunPhase.Menu && g.Phase != RunPhase.Over ? g : null;
    }

    private void Give(ItemDef d, int star)
    {
        var g = RunningGame();
        if (g == null) return;
        _data.Reindex();
        if (!g.Run.CheatGive(g.Run.MakeItem(d.Id, star))) ShowNotification(new GUIContent("The belly is full"));
    }
}
