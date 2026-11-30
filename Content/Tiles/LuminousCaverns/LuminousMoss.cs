using Microsoft.Xna.Framework;
using Primordium.Content.Items.Placeable;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Tiles.LuminousCaverns
{
	public class LuminousMoss : ModTile
	{
		// Random updates hit each tile rarely, so these are per-update odds, not per-second odds.
		private const int VineChance = 12;
		private const int GrassChance = 3;
		private const int FoliageChance = 8;
		private const int BlossomChance = 18;

		public override void SetStaticDefaults() {
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			Main.tileLighted[Type] = true;
			// Grass selects the edge frame. tileMoss would force the host to be stone, so the host stays lumenstone.
			TileID.Sets.Grass[Type] = true;
			TileID.Sets.NeedsGrassFraming[Type] = true;
			TileID.Sets.NeedsGrassFramingDirt[Type] = ModContent.TileType<Lumenstone>();

			int lumenstone = ModContent.TileType<Lumenstone>();
			Main.tileMerge[Type][lumenstone] = true;
			Main.tileMerge[lumenstone][Type] = true;

			RegisterItemDrop(ModContent.ItemType<LumenstoneBlock>());
			DustType = DustID.BlueMoss;
			HitSound = SoundID.Tink;
			AddMapEntry(new Color(40, 150, 150), CreateMapEntryName());
		}

		public override void ModifyFrameMerge(int i, int j, ref int up, ref int down, ref int left, ref int right, ref int upLeft, ref int upRight, ref int downLeft, ref int downRight) {
			// A side only grows moss when it faces air. Any solid block covers that side, the same as vanilla moss.
			Cover(i, j - 1, ref up);
			Cover(i, j + 1, ref down);
			Cover(i - 1, j, ref left);
			Cover(i + 1, j, ref right);
			Cover(i - 1, j - 1, ref upLeft);
			Cover(i + 1, j - 1, ref upRight);
			Cover(i - 1, j + 1, ref downLeft);
			Cover(i + 1, j + 1, ref downRight);
		}

		private static void Cover(int x, int y, ref int merge) {
			Tile tile = Framing.GetTileSafely(x, y);
			if (tile.HasTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType]) {
				merge = ModContent.TileType<LuminousMoss>();
			}
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			r = 0.06f;
			g = 0.24f;
			b = 0.28f;
		}

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
			// Like grass on dirt: a failed pickaxe hit strips the moss and leaves the stone.
			if (fail && !effectOnly) {
				Main.tile[i, j].TileType = (ushort)ModContent.TileType<Lumenstone>();
				WorldGen.SquareTileFrame(i, j);
			}
		}

		public override void RandomUpdate(int i, int j) {
			LumenShards.TryGrow(i, j);
			if (Main.netMode != NetmodeID.MultiplayerClient) {
				TrySpread(i, j);
			}

			Tile below = Framing.GetTileSafely(i, j + 1);
			if (!below.HasTile && below.LiquidAmount == 0 && WorldGen.genRand.NextBool(VineChance)) {
				TryGrow(i, j + 1, ModContent.TileType<Glowvine>(), 0);
			}

			Tile above = Framing.GetTileSafely(i, j - 1);
			if (!above.HasTile && above.LiquidAmount == 0) {
				bool planted = WorldGen.genRand.NextBool(GrassChance)
					&& TryGrow(i, j - 1, ModContent.TileType<LumenGrass>(), WorldGen.genRand.Next(LumenGrass.StyleCount));
				if (!planted && WorldGen.genRand.NextBool(FoliageChance)) {
					planted = TryGrow(i, j - 1, ModContent.TileType<Lumenfoliage>(), WorldGen.genRand.Next(Lumenfoliage.StyleCount));
				}

				if (!planted && WorldGen.genRand.NextBool(BlossomChance)) {
					TryGrow(i, j - 1, ModContent.TileType<Lumenblossom>(), WorldGen.genRand.Next(3));
				}
			}

			ResidualFissure.TryGrow(i, j);
		}

		// SpreadGrass refuses a host that is not marked clearable during world generation. Lumenstone stays unmarked
		// so later cave passes cannot eat the biome, and the moss converts an exposed neighbor itself.
		private void TrySpread(int i, int j) {
			int lumenstone = ModContent.TileType<Lumenstone>();
			bool spread = false;
			for (int x = i - 1; x <= i + 1; x++) {
				for (int y = j - 1; y <= j + 1; y++) {
					if ((x == i && y == j) || !ExposedLumenstone(x, y, lumenstone)) {
						continue;
					}

					Main.tile[x, y].TileType = Type;
					WorldGen.SquareTileFrame(x, y);
					spread = true;
				}
			}

			if (spread && Main.netMode == NetmodeID.Server) {
				NetMessage.SendTileSquare(-1, i - 1, j - 1, 3, 3);
			}
		}

		private static bool ExposedLumenstone(int i, int j, int lumenstone) {
			if (!WorldGen.InWorld(i, j, 10)) {
				return false;
			}

			Tile tile = Main.tile[i, j];
			if (!tile.HasTile || tile.IsActuated || tile.TileType != lumenstone) {
				return false;
			}

			bool exposed = false;
			for (int x = i - 1; x <= i + 1; x++) {
				for (int y = j - 1; y <= j + 1; y++) {
					if (!WorldGen.InWorld(x, y, 1)) {
						continue;
					}

					Tile near = Main.tile[x, y];
					if (near.LiquidAmount > 0 && near.LiquidType == LiquidID.Lava) {
						return false;
					}

					if (!near.HasTile || !Main.tileSolid[near.TileType] || Main.tileSolidTop[near.TileType]) {
						exposed = true;
					}
				}
			}

			return exposed;
		}

		private static bool TryGrow(int x, int y, int type, int style) {
			if (!WorldGen.InWorld(x, y, 2)) {
				return false;
			}

			if (!WorldGen.PlaceTile(x, y, type, mute: true, style: style)) {
				return false;
			}

			if (Main.netMode == NetmodeID.Server) {
				NetMessage.SendTileSquare(-1, x, y);
			}

			return true;
		}
	}
}
