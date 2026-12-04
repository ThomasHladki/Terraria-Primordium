using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// Bright cyan burst that covers a dormant rift for the second before the Luminous Anomaly arrives.
	/// </summary>
	public class LuminousAnomalyRiftFlash : ModProjectile
	{
		public override string Texture => "Primordium/Content/Projectiles/LuminousAnomalyBolt";

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 60;
			Projectile.alpha = 255;
		}

		public override void AI() {
			Projectile.velocity = Vector2.Zero;
			if (Projectile.localAI[0] == 0f) {
				Projectile.localAI[0] = 1f;
				if (!Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.9f, Pitch = 0.2f }, Projectile.Center);
			}

			if (Main.dedServ)
				return;

			float cover = Cover();
			Lighting.AddLight(Projectile.Center, 0.55f * cover, 1.25f * cover, 1.45f * cover);
			if (Main.rand.NextBool(3)) {
				Vector2 offset = Main.rand.NextVector2Circular(78f, 92f);
				Dust mote = Dust.NewDustDirect(Projectile.Center + offset, 0, 0, DustID.IceTorch, newColor: new Color(150, 240, 255));
				mote.noGravity = true;
				mote.velocity = -offset * 0.018f;
				mote.scale = Main.rand.NextFloat(0.7f, 1.15f);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			float cover = Cover();
			if (cover <= 0.01f)
				return false;

			SpriteBatch spriteBatch = Main.spriteBatch;
			Vector2 center = Projectile.Center - Main.screenPosition;

			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			LuminousAnomalyLaser.DrawEllipse(center, 108f, 126f, new Color(40, 170, 210) * (cover * 0.22f));
			LuminousAnomalyLaser.DrawEllipse(center, 68f, 82f, new Color(90, 220, 255) * (cover * 0.38f));
			LuminousAnomalyLaser.DrawEllipseRing(center, 92f, 108f, 2.4f, new Color(190, 255, 255) * (cover * 0.7f));
			LuminousAnomalyLaser.DrawEllipse(center, 22f, 28f, new Color(210, 255, 255) * (cover * 0.5f));
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		private float Cover() {
			float elapsed = 1f - Projectile.timeLeft / 60f;
			if (elapsed < 0.84f)
				return MathHelper.Clamp(elapsed / 0.06f, 0f, 1f);

			return MathHelper.Clamp((1f - elapsed) / 0.16f, 0f, 1f);
		}
	}
}