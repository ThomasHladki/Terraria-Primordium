using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Primordium.Content.Tiles.LuminousCaverns
{
	// Decorative landmark. Every tile is non-solid and refuses destruction, including when the ground under it is mined.
	public class DormantRift : ModTile
	{
		public const int Width = 12;
		public const int Height = 14;
		public const int FloorWidth = 36;
		public const int AirHeight = 22;
		public const int FrameStep = 18;

		public override void SetStaticDefaults() {
			Main.tileFrameImportant[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileSolid[Type] = false;
			Main.tileSolidTop[Type] = false;
			Main.tileBlockLight[Type] = false;
			Main.tileCut[Type] = false;
			Main.tileLavaDeath[Type] = false;
			TileID.Sets.DisableSmartCursor[Type] = true;
			// The solid tile directly under the arch cannot be mined or block-swapped, the same way a chest holds its floor.
			TileID.Sets.PreventsTileRemovalIfOnTopOfIt[Type] = true;
			TileID.Sets.PreventsTileReplaceIfOnTopOfIt[Type] = true;

			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.Width = Width;
			TileObjectData.newTile.Height = Height;
			TileObjectData.newTile.Origin = new Point16(0, Height - 1);
			TileObjectData.newTile.CoordinateWidth = 16;
			TileObjectData.newTile.CoordinateHeights = new int[Height];
			for (int row = 0; row < Height; row++) {
				TileObjectData.newTile.CoordinateHeights[row] = 16;
			}

			TileObjectData.newTile.CoordinatePadding = 2;
			TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
			TileObjectData.newTile.AnchorTop = AnchorData.Empty;
			TileObjectData.newTile.AnchorLeft = AnchorData.Empty;
			TileObjectData.newTile.AnchorRight = AnchorData.Empty;
			TileObjectData.newTile.AnchorWall = false;
			TileObjectData.newTile.FlattenAnchors = true;
			TileObjectData.newTile.LavaDeath = false;
			TileObjectData.newTile.WaterDeath = false;
			TileObjectData.addTile(Type);

			AddMapEntry(new Color(28, 36, 58), CreateMapEntryName());
		}

		public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
			fail = true;
			noItem = true;
		}

		public override bool CanExplode(int i, int j) => false;

		public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => false;

		public override bool CanPlace(int i, int j) => false;

		public override bool Slope(int i, int j) => false;

		public override void MouseOver(int i, int j) {
			Main.LocalPlayer.noThrow = 2;
		}

		public override bool RightClick(int i, int j) {
			if (!Main.dedServ)
				Main.NewText(Language.GetTextValue("Mods.Primordium.Tiles.DormantRift.Dormant"), new Color(90, 210, 220));

			return true;
		}

		public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak) {
			// Vanilla framing drops a multitile when its anchor fails. This object has no anchor.
			noBreak = true;
			return false;
		}

		public override void HitWire(int i, int j) {
			Disarm(i, j);
		}

		public override void NearbyEffects(int i, int j, bool closer) {
			if (Main.netMode != NetmodeID.MultiplayerClient)
				Disarm(i, j);

			if (Main.dedServ || Main.tile[i, j].TileFrameX != 0 || Main.tile[i, j].TileFrameY != 0)
				return;

			if (Main.GameUpdateCount % 40 != 0)
				return;

			Vector2 position = new Vector2((i + Width / 2f) * 16f, (j + Height / 2f) * 16f);
			Color color = Main.rand.NextBool(4) ? new Color(168, 130, 220) : new Color(90, 210, 220);
			Dust dust = Dust.NewDustPerfect(position, DustID.TintableDustLighted, new Vector2(Main.rand.NextFloat(-0.12f, 0.12f), Main.rand.NextFloat(-0.2f, -0.04f)), 80, color, Main.rand.NextFloat(0.35f, 0.55f));
			dust.noGravity = true;
			dust.noLight = true;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			// One light for the whole arch. Lighting every tile would stack into a flood.
			if (Main.tile[i, j].TileFrameX != 0 || Main.tile[i, j].TileFrameY != 0)
				return;

			float pulse = 0.86f + 0.14f * (float)System.Math.Sin(Main.GameUpdateCount / 80f);
			Vector2 center = new Vector2((i + Width / 2f) * 16f, (j + Height * 0.46f) * 16f);
			Lighting.AddLight(center, 0.1f * pulse, 0.32f * pulse, 0.38f * pulse);
		}

		private static void Disarm(int i, int j) {
			Tile tile = Main.tile[i, j];
			if (!tile.HasActuator && !tile.IsActuated)
				return;

			tile.HasActuator = false;
			tile.IsActuated = false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j, 1);
		}
	}
}
