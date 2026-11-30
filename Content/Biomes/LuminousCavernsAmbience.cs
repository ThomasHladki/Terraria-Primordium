using Microsoft.Xna.Framework;
using Primordium.Content.Dusts;
using Terraria;
using Terraria.ModLoader;

namespace Primordium.Content.Biomes
{
	// Visual only. Each client spawns its own motes; nothing is synced and the server does no work.
	public class LuminousCavernsAmbience : ModSystem
	{
		private static readonly Color Cyan = new Color(110, 235, 245);
		private static readonly Color Violet = new Color(176, 120, 235);

		public override void PostUpdateEverything() {
			if (Main.dedServ || Main.gameMenu)
				return;

			Player player = Main.LocalPlayer;
			if (!player.active || !player.InModBiome<LuminousCavernsBiome>())
				return;

			if (Main.GameUpdateCount % 8 != 0)
				return;

			int originX = (int)(player.Center.X / 16f);
			int originY = (int)(player.Center.Y / 16f);
			for (int attempt = 0; attempt < 12; attempt++) {
				int i = originX + Main.rand.Next(-50, 51);
				int j = originY + Main.rand.Next(-32, 33);
				if (!WorldGen.InWorld(i, j, 8) || WorldGen.SolidTile(i, j))
					continue;

				Tile tile = Main.tile[i, j];
				if (tile.LiquidAmount > 0)
					continue;

				Vector2 position = new Vector2(i * 16 + Main.rand.Next(16), j * 16 + Main.rand.Next(16));
				float direction = Main.rand.NextBool() ? 1f : -1f;
				Vector2 drift = new Vector2(direction * Main.rand.NextFloat(0.08f, 0.18f), Main.rand.NextFloat(-0.05f, 0.02f));
				Color color = Main.rand.NextBool() ? Violet : Cyan;
				Dust dust = Dust.NewDustPerfect(position, ModContent.DustType<LumenMote>(), drift, 70, color, Main.rand.NextFloat(0.35f, 0.65f));
				dust.color = color;
				dust.noLight = true;
				dust.customData = new LumenMote.State { Drift = drift };
				return;
			}
		}
	}
}
