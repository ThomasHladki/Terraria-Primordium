using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Tiles.LuminousCaverns;
using Primordium.Content.Walls;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace Primordium.Common.Systems
{
	public readonly struct DormantRiftLocation
	{
		public int BiomeIndex { get; init; }
		public Point Origin { get; init; }
		public Point Center { get; init; }
		public int Width { get; init; }
		public int Height { get; init; }
		public Rectangle Clearing { get; init; }
	}

	public partial class LuminousCavernsWorldGen
	{
		public static IReadOnlyList<DormantRiftLocation> Rifts => SavedRifts;

		public static bool TryGetRiftForBiome(int biomeIndex, out DormantRiftLocation rift) {
			for (int i = 0; i < SavedRifts.Count; i++) {
				if (SavedRifts[i].BiomeIndex == biomeIndex) {
					rift = SavedRifts[i];
					return true;
				}
			}

			rift = default;
			return false;
		}

		public static bool TryGetNearestRift(Point tile, out DormantRiftLocation rift) {
			rift = default;
			if (SavedRifts.Count == 0)
				return false;

			int best = 0;
			long bestDistance = long.MaxValue;
			for (int i = 0; i < SavedRifts.Count; i++) {
				long dx = SavedRifts[i].Center.X - tile.X;
				long dy = SavedRifts[i].Center.Y - tile.Y;
				long distance = dx * dx + dy * dy;
				if (distance < bestDistance) {
					bestDistance = distance;
					best = i;
				}
			}

			rift = SavedRifts[best];
			return true;
		}

		// Developer insertion. Uses the same clearing and placement as world generation, and refuses a second portal in that cavern.
		public static bool TryInsertRift(int biomeIndex, out string reason) {
			IReadOnlyList<Rectangle> biomes = Locate();
			if (biomeIndex < 0 || biomeIndex >= biomes.Count) {
				reason = "That Luminous Caverns biome is not in this world.";
				return false;
			}

			if (TryGetRiftForBiome(biomeIndex, out _)) {
				reason = "This cavern already has a Dormant Rift.";
				return false;
			}

			Rectangle bounds = biomes[biomeIndex];
			BiomeArea area = new() {
				Bounds = bounds,
				Mask = InsetMask(bounds, 8)
			};
			if (!TryPlace(area, biomeIndex, out _, out reason))
				return false;

			return true;
		}

		private void PlaceRifts(GenerationProgress progress, GameConfiguration configuration) {
			progress.Message = Language.GetTextValue("Mods.Primordium.WorldGen.DormantRift");
			SavedRifts.Clear();
			if (Areas.Count == 0)
				return;

			for (int i = 0; i < Areas.Count; i++) {
				progress.Set((i + 1) / (double)Areas.Count);
				StripClutter(Areas[i]);
				if (!TryPlace(Areas[i], i, out DormantRiftLocation rift, out string reason)) {
					Mod.Logger.Warn($"Dormant Rift: luminous cavern {i + 1} has no portal. {reason}");
					continue;
				}

				Mod.Logger.Info($"Dormant Rift: luminous cavern {i + 1} portal at {rift.Origin.X},{rift.Origin.Y}.");
			}
		}

		private static void SaveRifts(TagCompound tag) {
			int count = SavedRifts.Count;
			int[] biome = new int[count];
			int[] originX = new int[count];
			int[] originY = new int[count];
			int[] width = new int[count];
			int[] height = new int[count];
			int[] clearX = new int[count];
			int[] clearY = new int[count];
			int[] clearWidth = new int[count];
			int[] clearHeight = new int[count];
			for (int i = 0; i < count; i++) {
				DormantRiftLocation rift = SavedRifts[i];
				biome[i] = rift.BiomeIndex;
				originX[i] = rift.Origin.X;
				originY[i] = rift.Origin.Y;
				width[i] = rift.Width;
				height[i] = rift.Height;
				clearX[i] = rift.Clearing.X;
				clearY[i] = rift.Clearing.Y;
				clearWidth[i] = rift.Clearing.Width;
				clearHeight[i] = rift.Clearing.Height;
			}

			tag["riftBiome"] = biome;
			tag["riftOriginX"] = originX;
			tag["riftOriginY"] = originY;
			tag["riftWidth"] = width;
			tag["riftHeight"] = height;
			tag["riftClearX"] = clearX;
			tag["riftClearY"] = clearY;
			tag["riftClearWidth"] = clearWidth;
			tag["riftClearHeight"] = clearHeight;
		}

		private static void LoadRifts(TagCompound tag) {
			SavedRifts.Clear();
			if (!tag.ContainsKey("riftOriginX"))
				return;

			int[] biome = tag.GetIntArray("riftBiome");
			int[] originX = tag.GetIntArray("riftOriginX");
			int[] originY = tag.GetIntArray("riftOriginY");
			int[] width = tag.GetIntArray("riftWidth");
			int[] height = tag.GetIntArray("riftHeight");
			int[] clearX = tag.GetIntArray("riftClearX");
			int[] clearY = tag.GetIntArray("riftClearY");
			int[] clearWidth = tag.GetIntArray("riftClearWidth");
			int[] clearHeight = tag.GetIntArray("riftClearHeight");
			int count = originX.Length;
			for (int i = 0; i < count; i++) {
				if (i >= originY.Length || i >= width.Length || i >= height.Length || i >= clearX.Length || i >= clearY.Length || i >= clearWidth.Length || i >= clearHeight.Length)
					break;

				if (width[i] <= 0 || height[i] <= 0)
					continue;

				int biomeIndex = i < biome.Length ? biome[i] : i;
				Point origin = new(originX[i], originY[i]);
				Rectangle clearing = new(clearX[i], clearY[i], clearWidth[i], clearHeight[i]);
				SavedRifts.Add(new DormantRiftLocation {
					BiomeIndex = biomeIndex,
					Origin = origin,
					Center = new Point(origin.X + width[i] / 2, origin.Y + height[i] / 2),
					Width = width[i],
					Height = height[i],
					Clearing = clearing
				});
			}
		}

		private static bool TryPlace(BiomeArea area, int biomeIndex, out DormantRiftLocation rift, out string reason) {
			rift = default;
			if (!TryFindFloor(area, out int floorLeft, out int floorY)) {
				reason = "No clearing near the centre stayed inside the cavern and clear of protected tiles.";
				return false;
			}

			int center = floorLeft + DormantRift.FloorWidth / 2;
			int originX = center - DormantRift.Width / 2;
			int originY = floorY - DormantRift.Height;
			CarveClearing(area, floorLeft, floorY, originX);
			if (!StampPortal(originX, originY)) {
				reason = "The portal tiles did not all place.";
				ClearStamp(originX, originY);
				return false;
			}

			Rectangle clearing = new(floorLeft, floorY - DormantRift.AirHeight, DormantRift.FloorWidth, DormantRift.AirHeight + DormantRift.FloorWidth / 2 + 3);
			WorldGen.RangeFrame(clearing.Left - 2, clearing.Top - 2, clearing.Right + 2, clearing.Bottom + 2);
			GenVars.structures.AddProtectedStructure(new Rectangle(originX - 2, originY - 2, DormantRift.Width + 4, DormantRift.Height + 4));
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, clearing.Center.X, clearing.Center.Y, Math.Max(clearing.Width, clearing.Height));

			rift = new DormantRiftLocation {
				BiomeIndex = biomeIndex,
				Origin = new Point(originX, originY),
				Center = new Point(originX + DormantRift.Width / 2, originY + DormantRift.Height / 2),
				Width = DormantRift.Width,
				Height = DormantRift.Height,
				Clearing = clearing
			};
			SavedRifts.Add(rift);
			reason = "";
			return true;
		}

		private static bool TryFindFloor(BiomeArea area, out int floorLeft, out int floorY) {
			floorLeft = 0;
			floorY = 0;
			Point centre = area.Bounds.Center;
			int best = int.MaxValue;
			bool found = false;
			for (int radius = 0; radius <= 70 && !found; radius++) {
				for (int dy = -radius; dy <= radius; dy++) {
					for (int dx = -radius; dx <= radius; dx++) {
						if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
							continue;

						int candidateLeft = centre.X - DormantRift.FloorWidth / 2 + dx;
						int candidateFloor = centre.Y + dy;
						if (!ClearingFits(area, candidateLeft, candidateFloor))
							continue;

						int score = Math.Abs(dx) + Math.Abs(dy);
						if (score < best) {
							best = score;
							floorLeft = candidateLeft;
							floorY = candidateFloor;
							found = true;
						}
					}
				}
			}

			return found;
		}

		private static bool ClearingFits(BiomeArea area, int floorLeft, int floorY) {
			int right = floorLeft + DormantRift.FloorWidth - 1;
			int center = floorLeft + DormantRift.FloorWidth / 2;
			int originX = center - DormantRift.Width / 2;
			int originY = floorY - DormantRift.Height;
			if (!WorldGen.InWorld(floorLeft - 2, originY - 2, 20) || !WorldGen.InWorld(right + 2, floorY + 3, 20))
				return false;

			for (int x = floorLeft; x <= right; x++) {
				int air = ColumnAir(x, floorLeft);
				for (int dy = 0; dy <= air; dy++) {
					int y = floorY - dy;
					if (!area.Contains(x, y) || BlocksPlacement(Main.tile[x, y]))
						return false;
				}

				if (!area.Contains(x, floorY + 1) || BlocksPlacement(Main.tile[x, floorY + 1]))
					return false;
			}

			for (int x = originX; x < originX + DormantRift.Width; x++) {
				for (int y = originY; y < originY + DormantRift.Height; y++) {
					if (!area.Contains(x, y) || BlocksPlacement(Main.tile[x, y]))
						return false;
				}
			}

			return true;
		}

		private static int ColumnAir(int x, int floorLeft) {
			int center = floorLeft + DormantRift.FloorWidth / 2;
			int originX = center - DormantRift.Width / 2;
			double half = DormantRift.FloorWidth / 2.0;
			double t = (x + 0.5 - center) / half;
			double arch = Math.Sqrt(Math.Max(0, 1 - t * t));
			double wobble = 0.06 * Math.Sin(x * 0.73) + 0.04 * Math.Sin(x * 1.31 + 1.7);
			int air = (int)Math.Round(DormantRift.AirHeight * (0.48 + 0.52 * arch + wobble));
			air = Math.Clamp(air, 8, DormantRift.AirHeight + 2);
			if (x >= originX - 1 && x < originX + DormantRift.Width + 1)
				air = Math.Max(air, DormantRift.Height + 2);

			return air;
		}

		private static void CarveClearing(BiomeArea area, int floorLeft, int floorY, int originX) {
			ushort stone = (ushort)ModContent.TileType<Lumenstone>();
			ushort moss = (ushort)ModContent.TileType<LuminousMoss>();
			ushort wall = (ushort)ModContent.WallType<LumenstoneWallUnsafe>();
			int right = floorLeft + DormantRift.FloorWidth - 1;
			int grass = ModContent.TileType<LumenGrass>();
			int foliage = ModContent.TileType<Lumenfoliage>();
			int blossom = ModContent.TileType<Lumenblossom>();
			int shards = ModContent.TileType<LumenShards>();

			for (int x = floorLeft; x <= right; x++) {
				int surface = PlatformSurface(x, floorLeft, floorY, originX);
				int air = ColumnAir(x, floorLeft);
				for (int dy = 1; dy <= air; dy++)
					Empty(Main.tile[x, surface - dy], wall);
				for (int y = floorY; y < surface; y++)
					Empty(Main.tile[x, y], wall);

				int depth = PlatformDepth(x, floorLeft);
				for (int y = surface; y <= surface + depth; y++) {
					if (!WorldGen.InWorld(x, y, 5))
						continue;

					Tile tile = Main.tile[x, y];
					if (BlocksPlacement(tile))
						continue;

					tile.HasTile = true;
					tile.TileType = stone;
					tile.TileFrameX = 0;
					tile.TileFrameY = 0;
					tile.Slope = SlopeType.Solid;
					tile.IsHalfBlock = false;
					tile.LiquidAmount = 0;
				}
			}

			MossPlatformEdges(floorLeft, floorY);

			for (int x = floorLeft + 2; x <= right - 2; x++) {
				int surface = PlatformSurface(x, floorLeft, floorY, originX);
				bool besidePortal = x >= originX - 2 && x < originX + DormantRift.Width + 2;
				if (!besidePortal && WorldGen.genRand.NextBool(ResidualFissure.WorldGenChance))
					ResidualFissure.TryPlace(x, surface);

				if (besidePortal || !WorldGen.genRand.NextBool(3))
					continue;

				Main.tile[x, surface].TileType = moss;
				if (Main.tile[x, surface - 1].HasTile)
					continue;

				int roll = WorldGen.genRand.Next(10);
				if (roll < 5)
					WorldGen.PlaceTile(x, surface - 1, grass, mute: true, style: WorldGen.genRand.Next(LumenGrass.StyleCount));
				else if (roll < 8)
					WorldGen.PlaceTile(x, surface - 1, foliage, mute: true, style: WorldGen.genRand.Next(Lumenfoliage.StyleCount));
				else if (roll < 9)
					WorldGen.PlaceTile(x, surface - 1, blossom, mute: true, style: WorldGen.genRand.Next(3));
				else if (WorldGen.genRand.NextBool(2))
					WorldGen.PlaceObject(x, surface - 1, shards, mute: true, style: WorldGen.genRand.Next(LumenShards.StyleCount));
			}
		}

		private static void MossPlatformEdges(int floorLeft, int floorY) {
			ushort stone = (ushort)ModContent.TileType<Lumenstone>();
			ushort moss = (ushort)ModContent.TileType<LuminousMoss>();
			int right = floorLeft + DormantRift.FloorWidth - 1;
			int bottom = floorY + DormantRift.FloorWidth / 2;
			for (int x = floorLeft; x <= right; x++) {
				for (int y = floorY - 1; y <= bottom; y++) {
					if (!WorldGen.InWorld(x, y, 2))
						continue;

					Tile tile = Main.tile[x, y];
					if (!tile.HasTile || tile.TileType != stone)
						continue;

					bool exposed = !WorldGen.SolidTile(x - 1, y) || !WorldGen.SolidTile(x + 1, y)
						|| !WorldGen.SolidTile(x, y - 1) || !WorldGen.SolidTile(x, y + 1);
					if (exposed)
						tile.TileType = moss;
				}
			}
		}

		private static int PlatformSurface(int x, int floorLeft, int floorY, int originX) {
			if (x >= originX && x < originX + DormantRift.Width)
				return floorY;

			int bump = (int)Math.Round(Math.Sin((x - floorLeft) * 0.65) * 0.9);
			return floorY - Math.Clamp(bump, -1, 1);
		}

		private static int PlatformDepth(int x, int floorLeft) {
			int center = floorLeft + DormantRift.FloorWidth / 2;
			double radius = DormantRift.FloorWidth / 2.0;
			double nx = (x + 0.5 - center) / radius;
			if (nx * nx > 1)
				return 0;

			return (int)Math.Round(radius * Math.Sqrt(1 - nx * nx));
		}

		private static void TrimPlatformSpurs(int floorLeft, int floorY) {
			int right = floorLeft + DormantRift.FloorWidth - 1;
			TrimSpur(floorLeft, floorY, -1);
			TrimSpur(right, floorY, 1);
		}

		private static void TrimSpur(int startX, int floorY, int direction) {
			ushort stone = (ushort)ModContent.TileType<Lumenstone>();
			ushort moss = (ushort)ModContent.TileType<LuminousMoss>();
			int x = startX;
			for (int step = 0; step < 24; step++) {
				x += direction;
				if (!WorldGen.InWorld(x, floorY, 4))
					break;

				Tile floor = Main.tile[x, floorY];
				if (!floor.HasTile || (floor.TileType != stone && floor.TileType != moss))
					break;

				Tile below = Main.tile[x, floorY + 1];
				if (below.HasTile && Main.tileSolid[below.TileType])
					break;

				bool openAbove = true;
				for (int dy = 1; dy <= 3; dy++) {
					if (Main.tile[x, floorY - dy].HasTile && !Main.tileCut[Main.tile[x, floorY - dy].TileType])
						openAbove = false;
				}

				if (!openAbove)
					break;

				for (int dy = 1; dy <= 3; dy++) {
					Tile above = Main.tile[x, floorY - dy];
					if (above.HasTile && Main.tileCut[above.TileType]) {
						above.HasTile = false;
						above.TileType = 0;
					}
				}

				floor.HasTile = false;
				floor.TileType = 0;
				floor.TileFrameX = 0;
				floor.TileFrameY = 0;
				floor.Slope = SlopeType.Solid;
				floor.IsHalfBlock = false;
			}
		}

		private static void Empty(Tile tile, ushort wall) {
			if (IsVanillaGemWall(tile.WallType) || tile.WallType == 0)
				tile.WallType = wall;

			tile.HasTile = false;
			tile.TileType = 0;
			tile.TileFrameX = 0;
			tile.TileFrameY = 0;
			tile.Slope = SlopeType.Solid;
			tile.IsHalfBlock = false;
			tile.LiquidAmount = 0;
			tile.HasActuator = false;
			tile.IsActuated = false;
		}

		private static bool StampPortal(int originX, int originY) {
			ushort type = (ushort)ModContent.TileType<DormantRift>();
			for (int x = 0; x < DormantRift.Width; x++) {
				for (int y = 0; y < DormantRift.Height; y++) {
					Tile tile = Main.tile[originX + x, originY + y];
					tile.HasTile = true;
					tile.TileType = type;
					tile.TileFrameX = (short)(x * DormantRift.FrameStep);
					tile.TileFrameY = (short)(y * DormantRift.FrameStep);
					tile.Slope = SlopeType.Solid;
					tile.IsHalfBlock = false;
					tile.LiquidAmount = 0;
					tile.HasActuator = false;
					tile.IsActuated = false;
				}
			}

			for (int x = 0; x < DormantRift.Width; x++) {
				for (int y = 0; y < DormantRift.Height; y++) {
					Tile tile = Main.tile[originX + x, originY + y];
					if (!tile.HasTile || tile.TileType != type || tile.TileFrameX != x * DormantRift.FrameStep || tile.TileFrameY != y * DormantRift.FrameStep)
						return false;
				}
			}

			return true;
		}

		private static void ClearStamp(int originX, int originY) {
			ushort type = (ushort)ModContent.TileType<DormantRift>();
			ushort wall = (ushort)ModContent.WallType<LumenstoneWallUnsafe>();
			for (int x = 0; x < DormantRift.Width; x++) {
				for (int y = 0; y < DormantRift.Height; y++) {
					Tile tile = Main.tile[originX + x, originY + y];
					if (tile.HasTile && tile.TileType == type)
						Empty(tile, wall);
				}
			}
		}

		private static bool BlocksPlacement(Tile tile) {
			if (!tile.HasTile)
				return false;

			int type = tile.TileType;
			if (TileID.Sets.BasicChest[type] || TileID.Sets.BasicDresser[type])
				return true;

			return type == TileID.BlueDungeonBrick || type == TileID.GreenDungeonBrick || type == TileID.PinkDungeonBrick
				|| type == TileID.LihzahrdBrick || type == TileID.LihzahrdAltar || type == TileID.DemonAltar
				|| type == TileID.Containers || type == TileID.Containers2;
		}

		private static bool[,] InsetMask(Rectangle bounds, int inset) {
			bool[,] mask = new bool[bounds.Width, bounds.Height];
			for (int lx = 0; lx < bounds.Width; lx++) {
				for (int ly = 0; ly < bounds.Height; ly++) {
					mask[lx, ly] = lx >= inset && ly >= inset && lx < bounds.Width - inset && ly < bounds.Height - inset;
				}
			}

			return mask;
		}
	}
}
