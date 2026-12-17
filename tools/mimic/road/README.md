# Road maps (2026-12-16)

Scripts that made the nine chapters' road maps (docs/Mimic/field-view.md "Road maps walk on along the road",
docs/Mimic/art-and-audio.md "the road maps' roadside props"). They drive the imba-art-2d gpt-image skill's script
(path in `G`), write drafts under `GPTImage/` (gitignored) and install into `Assets/_Mimic/Art/Corridor/` and the
`CorridorTheme_<theme>.asset` files. Run from the project root.

| Script | Does |
|---|---|
| `chapters.py gen [theme...]` | every draft of a chapter: the far base (2), road + side ground tiles (2 each), 4 tall + 4 small props (`SPEC`) |
| `walk_art.py` | the castle's base and props (the first chapter done) |
| `seam_all.py theme[:road:side]...` / `ground_art.py seam` | ground tiles made exactly seamless (one axis at a time, strip in the proxy's own size, seam repainted through a mask) |
| `chapter_install.py <theme> <base stem> [side darkness]` | base -> corridor picture, props (cropped, <= 1024 px, own .meta), tiles (own .meta), the theme asset's road block |
| `props_install.py castle` / `ground_install.py castle` | the castle's props and tiles (before `chapter_install.py`) |
| `stages.py [theme...]` | the menu's stage pictures from the far bases (door at DiveCurtain's gate) |
| `simple.py [theme...]` | the SIMPLE flat-style maps (preset `map_simple`, 2026-12-16): every chapter an edit of chapter 1's pick, theme changed, 2 variants each |
| `simple_art.py gen [far tile prop post stage] [-- theme...]` | everything the walk needs from each pick (`PICKS`, `SPEC`): far picture, tiles, props, fence post, menu stage |
| `flatten_bands.py <tile>...` | takes the faint stripes `ground_art.py seam` leaves on flat tiles out (in place) |
| `simple_install.py [theme...]` | the simple maps into the game: far picture (moved so the path ends on the crest), tiles, props (weights), post, rails drawn in code, theme asset, stage |

`sprite_template.meta` is the TextureImporter .meta the install scripts start from (guid and sprite settings
replaced per file); it was the old near floor's, kept here when the near floors were removed.

Check every raw answer's size in `Temp/gpt_image_raw/` before picking: the proxy may answer a landscape edit in
portrait and the skill's script squashes it to the source's size.
