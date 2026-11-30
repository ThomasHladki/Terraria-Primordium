using Microsoft.Xna.Framework;
using Primordium.Content.Dusts;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Primordium.Content.Tiles.LuminousCaverns
{
	// A ground crack. It vents motes the way a geyser vents liquid, but the puff is only visual.
	public class ResidualFissure : ModTile
	{
		public const int StyleCount = 2;
		private const int GrowChance = 12;
		public const int WorldGenChance = 6;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileLavaDeath[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style2x1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16 };
			TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile, 2, 0);
			TileObjectData.newTile.AnchorValidTiles = new[] { ModContent.TileType<Lumenstone>(), ModContent.TileType<LuminousMoss>() };
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.RandomStyleRange = StyleCount;
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.newTile.WaterDeath = false;
			TileObjectData.newTile.LavaDeath = true;
			TileObjectData.addTile(Type);

			DustType = DustID.BlueMoss;
			HitSound = SoundID.Dig;
			AddMapEntry(new Color(40, 120, 140), CreateMapEntryName());
		}

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
			noItem = true;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			if (Main.tile[i, j].TileFrameX % 36 != 0)
				return;

			r = 0.03f;
			g = 0.1f;
			b = 0.13f;
		}

		public override void NearbyEffects(int i, int j, bool closer) {
			if (Main.dedServ || Main.tile[i, j].TileFrameX % 36 != 0 || !Main.rand.NextBool(140))
				return;

			Vector2 origin = new Vector2(i * 16 + 16, j * 16 + 12);
			int count = Main.rand.Next(3, 6);
			for (int n = 0; n < count; n++) {
				Vector2 drift = new Vector2(Main.rand.NextFloat(-0.12f, 0.12f), Main.rand.NextFloat(-0.42f, -0.18f));
				Color color = Main.rand.NextBool(3) ? new Color(214, 170, 255) : new Color(186, 255, 255);
				Dust dust = Dust.NewDustPerfect(origin + Main.rand.NextVector2Circular(6f, 2f), ModContent.DustType<LumenMote>(), drift, 0, color, Main.rand.NextFloat(0.55f, 0.9f));
				dust.color = color;
				dust.noLight = true;
				dust.customData = new LumenMote.State { Drift = drift, Lit = true };
			}
		}

		public static void TryGrow(int i, int j) {
			if (!WorldGen.genRand.NextBool(GrowChance))
				return;

			TryPlace(i, j);
		}

		// i, j is the floor tile. The crack occupies the air above it and the tile to the right.
		public static bool TryPlace(int i, int j) {
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return false;

			if (!WorldGen.InWorld(i, j, 10) || !OpenAbove(i, j - 1) || !OpenAbove(i + 1, j - 1))
				return false;

			if (!IsFloor(i, j) || !IsFloor(i + 1, j) || CountNearby(i, j) > 0)
				return false;

			int type = ModContent.TileType<ResidualFissure>();
			int style = WorldGen.genRand.Next(StyleCount);
			if (!WorldGen.PlaceObject(i, j - 1, type, mute: true, style: style))
				return false;

			Tile placed = Main.tile[i, j - 1];
			if (!placed.HasTile || placed.TileType != type)
				return false;

			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j - 1, 2, 2);

			return true;
		}

		private static bool OpenAbove(int x, int y) {
			if (!WorldGen.InWorld(x, y, 1))
				return false;

			Tile tile = Main.tile[x, y];
			return !tile.HasTile && tile.LiquidType != LiquidID.Lava;
		}

		private static bool IsFloor(int x, int y) {
			Tile tile = Main.tile[x, y];
			if (!tile.HasTile || tile.IsActuated || tile.Slope != SlopeType.Solid || tile.IsHalfBlock)
				return false;

			int type = tile.TileType;
			return type == ModContent.TileType<Lumenstone>() || type == ModContent.TileType<LuminousMoss>();
		}

		private static int CountNearby(int i, int j) {
			int type = ModContent.TileType<ResidualFissure>();
			int count = 0;
			for (int x = i - 14; x <= i + 15; x++) {
				for (int y = j - 6; y <= j + 4; y++) {
					if (!WorldGen.InWorld(x, y, 1))
						continue;

					Tile tile = Main.tile[x, y];
					if (tile.HasTile && tile.TileType == type && tile.TileFrameX % 36 == 0)
						count++;
				}
			}

			return count;
		}
	}
}
