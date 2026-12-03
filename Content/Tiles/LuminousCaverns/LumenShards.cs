using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Primordium.Content.Tiles.LuminousCaverns
{
	public class LumenShards : ModTile
	{
		// Each style is one floor crystal. The next frame is that crystal's ceiling alternate.
		public const int StyleCount = 6;
		public const int CeilingAlternate = 1;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileSpelunker[Type] = true;
			Main.tileShine2[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileID.Sets.DisableSmartCursor[Type] = true;

			int[] stone = { ModContent.TileType<Lumenstone>(), ModContent.TileType<LuminousMoss>() };

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16 };
			TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile, 1, 0);
			TileObjectData.newTile.AnchorValidTiles = stone;
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.StyleMultiplier = 2;
			TileObjectData.newTile.RandomStyleRange = StyleCount;
			TileObjectData.newTile.WaterDeath = false;
			TileObjectData.newTile.LavaDeath = false;

			TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
			TileObjectData.newAlternate.Origin = new Point16(0, 0);
			TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
			TileObjectData.newAlternate.AnchorTop = new AnchorData(AnchorType.SolidTile | AnchorType.SolidBottom, 1, 0);
			TileObjectData.addAlternate(CeilingAlternate);
			TileObjectData.addTile(Type);

			DustType = DustID.BlueCrystalShard;
			HitSound = SoundID.Shatter;
			AddMapEntry(new Color(110, 235, 245), CreateMapEntryName());
		}

		public override IEnumerable<Item> GetItemDrops(int i, int j) {
			yield return new Item(ModContent.ItemType<LumenShard>(), Main.rand.Next(1, 3));
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			r = 0.05f;
			g = 0.14f;
			b = 0.18f;
		}

		// Hallow crystals sprout from pearlstone a few at a time. These do the same on lumenstone and luminous moss.
		public static void TryGrow(int i, int j) {
			if (j <= Main.rockLayer && !Main.remixWorld) {
				return;
			}

			// A host update used to sprout a shard one time in five. Three in ten is about half again as often.
			if (WorldGen.genRand.Next(10) >= 3) {
				return;
			}

			int direction = WorldGen.genRand.Next(4);
			int x = i + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
			int y = j + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
			if (!WorldGen.InWorld(x, y, 10) || Main.tile[x, y].HasTile || Main.tile[x, y].LiquidAmount > 0) {
				return;
			}

			if (CountNearby(i, j) >= 2) {
				return;
			}

			if (direction == 2) {
				Place(x, y, ceiling: false);
			}
			else if (direction == 3) {
				Place(x, y, ceiling: true);
			}
		}

		// Older worlds stored each crystal as two stacked frames. Keep the half on the stone and drop the other.
		public static void ReframeSavedShards() {
			int type = ModContent.TileType<LumenShards>();
			for (int x = 0; x < Main.maxTilesX; x++) {
				for (int y = 0; y < Main.maxTilesY; y++) {
					Tile tile = Main.tile[x, y];
					if (!tile.HasTile || tile.TileType != type || tile.TileFrameY != 0) {
						continue;
					}

					if (y >= Main.maxTilesY - 1) {
						continue;
					}

					Tile below = Main.tile[x, y + 1];
					if (!below.HasTile || below.TileType != type || below.TileFrameY < 16) {
						continue;
					}

					int column = tile.TileFrameX / 18;
					if (column < 0 || column >= StyleCount) {
						column = 0;
					}

					bool ceiling = y > 0 && Main.tile[x, y - 1].HasTile && IsHost(Main.tile[x, y - 1].TileType);
					bool floor = y + 2 < Main.maxTilesY && Main.tile[x, y + 2].HasTile && IsHost(Main.tile[x, y + 2].TileType);
					if (ceiling && !floor) {
						tile.TileFrameX = (short)(column * 36 + 18);
						tile.TileFrameY = 0;
						below.HasTile = false;
					}
					else {
						below.TileFrameX = (short)(column * 36);
						below.TileFrameY = 0;
						tile.HasTile = false;
					}
				}
			}
		}

		private static void Place(int x, int y, bool ceiling) {
			int type = ModContent.TileType<LumenShards>();
			int style = WorldGen.genRand.Next(StyleCount);
			if (ceiling) {
				WorldGen.PlaceObject(x, y, type, mute: true, style: style, alternate: CeilingAlternate);
			}
			else {
				WorldGen.PlaceObject(x, y, type, mute: true, style: style);
			}

			if (Main.netMode == NetmodeID.Server) {
				NetMessage.SendTileSquare(-1, x - 1, y - 1, 3, 3);
			}
		}

		private static int CountNearby(int i, int j) {
			int type = ModContent.TileType<LumenShards>();
			int count = 0;
			for (int x = i - 6; x <= i + 6; x++) {
				for (int y = j - 6; y <= j + 6; y++) {
					if (!WorldGen.InWorld(x, y, 1)) {
						continue;
					}

					Tile tile = Main.tile[x, y];
					if (tile.HasTile && tile.TileType == type && tile.TileFrameY == 0) {
						count++;
					}
				}
			}

			return count;
		}

		private static bool IsHost(int type) {
			return type == ModContent.TileType<Lumenstone>() || type == ModContent.TileType<LuminousMoss>();
		}
	}
}
