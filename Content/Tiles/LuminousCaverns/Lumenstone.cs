using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Tiles.LuminousCaverns
{
	public class Lumenstone : ModTile
	{
		public override void SetStaticDefaults() {
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			Main.tileMergeDirt[Type] = true;
			Main.tileStone[Type] = true;
			Main.tileMerge[Type][Type] = true;
			Main.tileMerge[Type][TileID.Stone] = true;
			Main.tileMerge[TileID.Stone][Type] = true;
			// tileStone makes this tile frame as Stone. Stone drops its outline for Main.tileMoss only,
			// and that lookup is tileMerge[Stone], not tileMerge[this tile]. Luminous moss stays out of
			// tileMoss, so it has to be merged here or this side keeps an exposed-edge frame.
			Main.tileMerge[TileID.Stone][ModContent.TileType<LuminousMoss>()] = true;
			TileID.Sets.Conversion.Stone[Type] = true;
			TileID.Sets.CanBeClearedDuringOreRunner[Type] = true;

			DustType = DustID.Granite;
			HitSound = SoundID.Tink;
			AddMapEntry(new Color(33, 48, 66), CreateMapEntryName());
			Main.tileLighted[Type] = true;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			// Same light as luminous moss, so the join is not a black edge where one tile glows and the other does not.
			r = 0.02f;
			g = 0.14f;
			b = 0.16f;
		}

		public override void NumDust(int i, int j, bool fail, ref int num) {
			num = fail ? 1 : 3;
		}

		public override void RandomUpdate(int i, int j) {
			LumenShards.TryGrow(i, j);
		}
	}
}
