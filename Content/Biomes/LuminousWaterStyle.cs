using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Biomes
{
	public class LuminousWaterStyle : ModWaterStyle
	{
		public override int ChooseWaterfallStyle() => ModContent.GetInstance<LuminousWaterfallStyle>().Slot;

		public override int GetSplashDust() => DustID.Water;

		public override int GetDropletGore() => ModContent.GoreType<LuminousWaterDroplet>();

		public override void LightColorMultiplier(ref float r, ref float g, ref float b) {
			r = 0.75f;
			g = 0.72f;
			b = 1.25f;
		}

		public override Color BiomeHairColor() => new Color(140, 120, 255);
	}

	public class LuminousWaterfallStyle : ModWaterfallStyle
	{
		// The sheet keeps the vanilla waterfall's three tones, shifted to turquoise.
		// Overriding ColorMultiplier replaces the draw color and turns the fall opaque.
	}

	public class LuminousWaterDroplet : ModGore
	{
		public override void SetStaticDefaults() {
			GoreID.Sets.LiquidDroplet[Type] = true;
		}
	}

	// Visual only. Each client spawns its own motes; nothing is synced and the server does no work.
	public class LuminousWaterParticles : ModSystem
	{
		public override void PostUpdateEverything() {
			if (Main.dedServ)
				return;

			Player player = Main.LocalPlayer;
			if (!player.active || !player.InModBiome<LuminousCavernsBiome>())
				return;

			if (Main.GameUpdateCount % 6 != 0)
				return;

			int originX = (int)(player.Center.X / 16f);
			int originY = (int)(player.Center.Y / 16f);
			int spawned = 0;
			for (int attempt = 0; attempt < 10 && spawned < 2; attempt++) {
				int i = originX + Main.rand.Next(-45, 46);
				int j = originY + Main.rand.Next(-28, 29);
				if (!WorldGen.InWorld(i, j, 8))
					continue;

				Tile tile = Main.tile[i, j];
				if (tile.LiquidAmount < 100 || tile.LiquidType != LiquidID.Water)
					continue;

				Vector2 position = new Vector2(i * 16 + Main.rand.Next(4, 12), j * 16 + Main.rand.Next(4, 12));
				Color color = Main.rand.NextBool(3)
					? new Color(190, 120, 255)
					: new Color(120, 150, 255);
				Dust dust = Dust.NewDustPerfect(position, DustID.TintableDustLighted, new Vector2(Main.rand.NextFloat(-0.15f, 0.15f), Main.rand.NextFloat(-0.45f, -0.1f)), 40, color, Main.rand.NextFloat(0.45f, 0.75f));
				dust.noGravity = true;
				dust.noLight = true;
				spawned++;
			}
		}
	}
}
