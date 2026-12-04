using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// Cyan mark on the spot the Luminous Anomaly is about to reform into.
	/// </summary>
	public class LuminousAnomalyBlinkFlash : ModProjectile
	{
		public const int Duration = 24;

		public override string Texture => "Primordium/Content/Projectiles/LuminousAnomalyBolt";

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.alpha = 255;
		}

		public override void AI() {
			Projectile.velocity = Vector2.Zero;
			if (Main.dedServ)
				return;

			float cover = Cover();
			Lighting.AddLight(Projectile.Center, 0.12f * cover, 0.38f * cover, 0.48f * cover);
		}

		public override bool PreDraw(ref Color lightColor) {
			float cover = Cover();
			if (cover <= 0.01f)
				return false;

			SpriteBatch spriteBatch = Main.spriteBatch;
			Vector2 center = Projectile.Center - Main.screenPosition;
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			LuminousAnomalyLaser.DrawEllipse(center, 18f, 18f, new Color(70, 200, 230) * (cover * 0.22f));
			LuminousAnomalyLaser.DrawEllipseRing(center, 26f, 26f, 1.4f, new Color(140, 235, 255) * (cover * 0.4f));
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		private float Cover() {
			float elapsed = 1f - Projectile.timeLeft / (float)Duration;
			if (elapsed < 0.2f)
				return MathHelper.Clamp(elapsed / 0.2f, 0f, 1f);

			return MathHelper.Clamp((1f - elapsed) / 0.8f, 0f, 1f);
		}
	}
}
