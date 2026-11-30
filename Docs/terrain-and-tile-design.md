# Terrain framing and tilesheets

Reference for Primordium terrain. The Lumenstone and Luminous Moss join is the worked example. The merge line and the palette map are for that `tileStone` host. A different vanilla family needs its own branch in `WorldGen.TileFrame`.

## Where to look

| Resource | Path |
| --- | --- |
| Installed tModLoader | `C:\Games\Steam\steamapps\common\tModLoader\tModLoader.dll` |
| Decompiled reference | `C:\TerrariaAssets\Decompiled\tModLoader\` |
| `TileFrame` and merge | `WorldGen\Terraria.WorldGen.decompiled.cs` (`TileFrame`, `TileMergeAttempt`) |
| Merge hook dispatch | `TileLoader\Terraria.ModLoader.TileLoader.decompiled.cs` (`ModifyFrameMerge` calls `GetTile(type)`) |
| Vanilla sheets | `References/Library/sprites/Tiles/` and `References/Library/sprites/Walls/` |
| How to regenerate a decompile | `Tools/ModSpriteLibrary/README.md` |
| Proven host | `Content/Tiles/LuminousCaverns/Lumenstone.cs`, `Lumenstone.png` |
| Proven surface | `Content/Tiles/LuminousCaverns/LuminousMoss.cs`, `LuminousMoss.png` |
| Saved-frame reframe | `Common/Systems/LuminousCavernsWorldGen.cs` (`OnWorldLoad`) |
| Vine host check | `Content/Tiles/LuminousCaverns/Glowvine.cs` |
| Natural vs safe wall | `Content/Walls/LumenstoneWall.cs` |
| Previous moss sheet, before the palette correction | `C:\TerrariaAssets\Backups\luminous-seam-exp1\LuminousMoss.png` |

Do not pack or commit vanilla sheets into the mod. Use them as local references.

## Proven Lumenstone and Luminous Moss pattern

`Lumenstone` sets `Main.tileStone`. At the start of `WorldGen.TileFrame`, a `tileStone` tile's working type becomes `TileID.Stone` (1). Neighbors that are also `tileStone` are read as 1. Luminous Moss is not `tileStone` and is not `Main.tileMoss`.

Vanilla Stone then runs `TileMergeAttempt(1, Main.tileMoss, ...)`. That rewrites a Blue Moss neighbor to 1, so the stone tile picks an interior frame. Luminous Moss is absent from `tileMoss`, and `Main.tileMerge[Lumenstone]` is never consulted because the working type is already 1. The moss side stayed foreign, the dirt-merge pass turned it into `-1`, and the tile drew an exposed-edge cell.

Exposed-edge cells seen on that join, as examples for this sheet, not as a rule for every tile:

- `(18, 0)`, `(0, 0)`, `(18, 36)`, `(72, 0)`

Interior cells used once the moss neighbor counted as Stone:

- `(18, 18)`, `(36, 18)`, `(54, 18)`

The edge cells of `References/Library/sprites/Tiles/Stone.png` contain black pixels. The interior cells do not. Swapping in vanilla Stone and Blue Moss sheets left the line in place, because the line is the frame, not the custom palette. Registering the custom moss on Stone's merge table removed it:

```csharp
Main.tileMerge[TileID.Stone][ModContent.TileType<LuminousMoss>()] = true;
```

That line is in `Lumenstone.SetStaticDefaults`. `TileLoader.ModifyFrameMerge` cannot host it: the loader looks up the rewritten type, and vanilla Stone has no mod tile.

`LuminousMoss` still uses `TileID.Sets.Grass`, `NeedsGrassFraming`, and `NeedsGrassFramingDirt = Lumenstone`. It does not set `Main.tileMoss`. `ModifyFrameMerge` and `Cover` remain. Removing them made the join worse. They are part of this moss tile, not a template that marks every solid neighbor as the surface type on unrelated tiles.

`OnWorldLoad` reframes each moss tile and the Lumenstone tile on each cardinal side. Frame coordinates are stored in the world. Reloading the mod does not recompute them. The pass is idempotent and does not change tile types. Do not regenerate the cavern for a framing change.

### Texture correction

`Lumenstone.png` is the canonical stone body. `LuminousMoss.png` keeps the vanilla Blue Moss atlas (`288×396`, 18-pixel grid, same transparency). Each pixel whose color exists in vanilla `Stone.png` was replaced with the Lumenstone color for that exact vanilla color. Growth pixels kept the existing cyan and blue colors. 6,325 stone pixels changed. They were the 19.41% of stone-palette pixels that did not match the host shade.

| Vanilla Stone | Lumenstone |
| --- | --- |
| `(23, 23, 23)`, `(30, 19, 12)` | `(12, 12, 29)` |
| `(64, 64, 64)` | `(20, 20, 45)` |
| `(99, 99, 99)`, `(114, 81, 56)` | `(29, 29, 61)` |
| `(128, 128, 128)`, `(151, 107, 75)` | `(38, 38, 75)` |
| `(165, 165, 165)` | `(51, 53, 96)` |
| `(203, 203, 203)` | `(70, 74, 122)` |

A same-cell copy of `Lumenstone.png` cannot fill moss-only rows. Map by vanilla stone color. Do not run a second brightness ramp. Do not recolor growth pixels with this map. The vanilla moss outline is a growth color. Treating it as stone draws a line on the join.

## Effective tile identity

Before setting `tileMerge`, read `TileFrame` and answer:

- Registered type, and the type the framer actually uses.
- Which `Main.tileMerge` row is indexed.
- Whether neighbors are rewritten (`tileStone` neighbors become 1).
- Which vanilla branch runs (`tileMoss`, grass, dirt, brick, conversion).
- Whether the relationship is directional.
- Whether the sheet has transition frames for that branch.

Properties that change identity or the branch: `Main.tileStone`, `Main.tileMoss`, `Main.tileMerge`, `Main.tileMergeDirt`, `Main.tileBlendAll`, `Main.tileSolid`, `Main.tileBlockLight`, `TileID.Sets.Grass`, `NeedsGrassFraming`, `NeedsGrassFramingDirt`, `TileID.Sets.Conversion`.

Confirm them in the installed decompile. Do not widen a vanilla merge row beyond the custom tile that needs it. Check other stone-like tiles that also frame as type 1, because they share that row.

## New terrain

Identify the closest vanilla arrangement first: stone and moss, dirt and grass, mud and jungle grass, mushroom grass, corrupt or crimson or hallowed grass, ebonstone, crimstone, pearlstone, sand and its biome sands, ice and its biome ices, natural and crafted walls, vines, surface plants.

Read the vanilla `TileFrame` branch and the extracted sheet. Do not invent a second renderer until that path cannot express the join.

Give each material family one canonical base sheet. Derivatives that are the same material keep its palette, shading, density, scale, frame grid, transparency, and padding. A derivative that is supposed to look like a different material needs an explicit transform, not a newly generated stone pattern.

Prefer, in order: palette map, mask recolor, composition onto a verified atlas, reuse of an established frame layout. Use the sprite pipeline for an original material swatch or a plant detail. Assemble the final atlas so dimensions, frame size, spacing, padding, and every transition cell stay where the framer expects them.

Do not run a structured tilesheet through inventory processing: cropping transparent regions, changing the pixel grid, resizing the atlas, deleting disconnected pixels, aggressive palette reduction, moving frames, stripping padding, or filling cells that are transparent on purpose.

## Grass, moss, and other surface covers

Name the host. Learn which frames vanilla uses for air, for the host, and for unrelated solids. The air face shows the growth. The face against the host continues the host pixels, with no extra outline and no second pattern.

Floors, ceilings, walls, inner corners, and outer corners are separate frames. A slope or half-block is still the vanilla slope path: sloped sides are cleared before the merge pass, which is what Stone does. Do not special-case them unless a captured frame coordinate shows the wrong cell.

`ModifyFrameMerge` is for a tile whose own `ModifyFrameMerge` actually runs. It does not run for a `tileStone` tile. Add one only after the frame coordinates show a neighbor being classified wrong.

## Infection and other conversions

Read the vanilla conversion set, spread, and purify path before registering `TileID.Sets.Conversion` or a spread call. Decide explicitly whether the tile spreads, whether it can be purified, and what it drops. A decorative or biome stone is not an infection unless the design says it is.

Also check biome detection, mining, map color, light, and merges with vanilla and with Thorium or Spirit terrain. Luminous Moss spreads only by its own `RandomUpdate`. It converts an exposed Lumenstone neighbor directly. `WorldGen.SpreadGrass` refuses the host because Lumenstone is not `CanBeClearedDuringGeneration`, and that flag stays off so later cave passes cannot eat the biome. Do not generalize the spread.

## Walls

Walls are not foreground tiles. Read a vanilla wall sheet and `ModWall` before reusing block framing. Match wall size, spacing, and repetition. Decide housing (`Main.wallHouse`), spawn behavior, and the drop.

`LumenstoneWall` is the safe crafted wall. `LumenstoneWallUnsafe` is the natural wall, same texture, not a house wall, and it drops the crafted item. Related walls should share the stone palette and stay quieter than the foreground blocks.

## Vines and attached plants

Read a vanilla vine, then the host check. `Glowvine.TileFrame` allows only Glowvine or Luminous Moss above it, and kills the tile otherwise. It does not stay attached when that moss becomes Lumenstone. `LuminousMoss.KillTile` turns a failed mine into Lumenstone, so a vine on that tile falls. Any new attachment has to say whether the uncovered host still counts.

Set direction, anchor, max length, liquid, light, and the random-update chance in the tile. Sync placement with `NetMessage.SendTileSquare` when the server places it. On load, a missing host must not leave a floating segment. Search the local column, not the map. `Glowvine.MaxLength` is 12.

## Flags change gameplay

A flag can change mining, pick power, drops, stripping the surface off the host, spread, conversion, ore replacement, plant growth, explosions, biome counts, light, and who is allowed to frame the tile. Read the flag's uses in the decompile before setting it for a visual fix.

## Diagnostic

1. **Vanilla control.** Place or find the vanilla pair in the same shapes.
2. **Separate code from art.** In a disposable test, point the custom tiles at the vanilla sheets. Restore the custom sheets afterward. If the seam stays, the frame is wrong. If it disappears, the atlas is wrong. Do not change both in one pass.
3. **Frame coordinates.** Read `TileFrameX` and `TileFrameY` on the tile and its neighbors. Open that cell in the sheet. Name it: interior, exposed edge, transition, corner, or overlay.
4. **Effective identity.** Confirm the working type and the merge row inside `TileFrame`.
5. **One change.** Keep the last version that looked better.
6. **Then the pixels.** After the frames are right, fix palette, mask, and transparency. Do not rebuild the whole sheet for a few wrong pixels.

## Saved worlds

If the fix changes which frame is chosen, old chunks still store the old coordinates. Reframe the affected type and the tiles that share the bad join. Make the pass safe to run on every load. Do not scan unrelated tiles, do not change tile types, and do not rebuild the biome. New placements already frame through `TileFrame`.

## Done means looked at

Check the arrangements that the tile can actually form: isolated, rectangle, floor, ceiling, wall, both corners, diagonal neighbors, mixed tiles, covered and bare host, slope, half-block, actuator if the tile can be actuated, mine, place, remove a neighbor, attached plants, worldgen, save and reload, and a multiplayer host if the tile places or grows anything.

Newly placed tiles and tiles loaded from a save are different tests. A clean compile is not one of them. Say which of these were actually seen.

## Cost and other mods

Use the vanilla framer when it can express the join. Do not add a `PostDraw` seam, a global frame detour, or an IL hook for a merge miss. Do not rescan the world every tick, reload textures per frame, or grow plants without a length cap. Leave other mods' tiles alone except for a merge you have shown you need.

## Underground backgrounds

`Main.DrawBackground` in `C:\TerrariaAssets\Decompiled\tModLoader\Main\Terraria.Main.decompiled.cs` draws these sheets. There is no separate background renderer in this mod. `LuminousCavernsBackgroundStyle.FillTextureArray` only fills slots 0 through 3.

| Slot | What it is | How the repeat is chosen |
| --- | --- | --- |
| 0 | Top transition, 16px tall | `TextureAssets.Background[slot].Width() - 32` |
| 1 | Upper underground layer, 96px tall | `Width() - 32` |
| 2 | Rock-layer transition, 16px tall | `num6 = 128`, hardcoded |
| 3 | Cavern layer, 96px tall | the same hardcoded 128 |

The installed decompile sets that 128 at the close-layer block (around line 51395) and does not set it again before the cavern loop. Each tile samples `new Rectangle(16 * n + shift + 16, ...)`. `shift` is a rounded 16-pixel remainder, and a result of -8 is forced to 8. The tile that starts at x=128 is therefore drawn immediately after the tile that ends on column 127. On a 160-wide sheet whose last 32 pixels equal its first 32, that join is column 127 against column 0, and the following tile continues from column 16. Both the width-minus-32 path and the hardcoded path then repeat every 128.

A 192-wide sheet is not rejected. Its far layers repeat every 160, which matched the old Luminous Caverns art. Its close layers still repeat every 128, and that cut landed on column 143 against column 16. That pair was about 10 levels apart. The designed 160-pixel wrap was about 1.2. The seam moved with the camera because `shift` changes as the screen scrolls, so the bad cut slides across the view.

The rebuilt sheets are 160x16 and 160x96. Thirty-two columns were removed from the old 160-pixel unique period at the quietest join (column 97 of that period, delta 1.167), the remaining 128 columns wrap, and the first 32 are copied onto the end. Transitions are the top 16 rows of the matching layer. Nothing was scaled. The 192-wide originals are in `C:\TerrariaAssets\Backups\luminous-caverns-backgrounds\`.

`Tools/sprites/backgrounds.py` is the packer. `underground_background` in `Tools/sprites/categories.json` sends one canonical scene through that packer instead of the inventory crop. The review page shows every set on its own, tiles it with this sampling, scrolls it, and approves or rejects the four files together. Rebuilding overlap from an edited layer also rewrites both transitions. An approved set is not rebuilt unless someone revises it first.

Check the repeating core. Do not require the first and last columns of the whole 160-pixel file to match. A low colour delta only means the join is numerically quiet. The scrolling preview is still required, because a valid repeat can look like a stamp. Do not disable `caveParallax` to hide a join.

## Dormant Rift

The Dormant Rift is the Luminous Caverns landmark, not a terrain tile. It does not use `tileStone`, moss framing, or an inventory item.

| Piece | Path |
| --- | --- |
| Multitile | `Content/Tiles/LuminousCaverns/DormantRift.cs` |
| Placement, clearing, and saved coordinates | `Common/Systems/LuminousCavernsWorldGen.Rift.cs` |
| Test command | `/luminous rift` in `Common/Commands/LuminousCavernsCommand.cs` |

The sheet is 12 tiles wide and 14 tall. Each cell is 16 pixels. The game skips 2 pixels between cells, so the installed texture is 214 by 250, but those gutters are filled from the neighbouring stone. The file reads as one solid arch. Review art is the continuous 192 by 224 design. Packing fills the gutters after approval and shifts the art down until the lowest stone pixel sits on the bottom row, so the pillars rest on the floor. Do not draw the tiles as separate sprites.

The object is frame-important and non-solid. `TileFrame` returns false so the furniture anchor check cannot delete it when the floor is mined. `CanKillTile`, `KillTile`, `CanExplode`, `CanReplace`, and `Slope` refuse picks, explosions, block swap, and hammers. Actuators are cleared from `HitWire` and `NearbyEffects`. There is no placeable item.

World generation places one portal per cavern after Final Cleanup, near the centre of that cavern's mask. The platform top stays level under the portal, with only a tile or so of rise beside it, and the stone under that top is a semicircle. The sides stop at that semicircle. The coordinates are stored with the biome bounds. `/luminous rift` runs the same placement in a world that already has the cavern and will not add a second portal. It does not run on world load.
