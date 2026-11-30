using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// Cyan bolt thrown by the Luminous Anomaly. It passes through stone, same as the thing that fired it.
	/// </summary>
	public class LuminousAnomalyBolt : ModProjectile
	{
		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

		public override void SetDefaults() {
			Projectile.width = 26;
			Projectile.height = 12;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 150;
			Projectile.alpha = 0;
		}

		public override void AI() {
			if (Projectile.velocity.LengthSquared() > 0.01f)
				Projectile.rotation = Projectile.velocity.ToRotation();
			if (Main.dedServ)
				return;

			Projectile.localAI[1]++;
			float pulse = 0.55f + 0.45f * System.MathF.Abs(System.MathF.Sin(Projectile.localAI[1] * 0.55f));
			Lighting.AddLight(Projectile.Center, 0.12f + pulse * 0.25f, 0.35f + pulse * 0.45f, 0.5f + pulse * 0.4f);
			if (Projectile.localAI[0] == 0f) {
				Projectile.localAI[0] = 1f;
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.55f, Pitch = 0.35f }, Projectile.Center);
			}

			Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			Vector2 side = forward.RotatedBy(MathHelper.PiOver2);
			Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch);
			mote.noGravity = true;
			mote.velocity = forward * -0.4f + side * Main.rand.NextFloat(-0.4f, 0.4f);
			mote.scale = 0.9f + pulse * 0.4f;

			Dust spark = Dust.NewDustDirect(Projectile.Center, 0, 0, Main.rand.NextBool(4) ? DustID.Shadowflame : DustID.Electric);
			spark.noGravity = true;
			spark.position = Projectile.Center + forward * Main.rand.NextFloat(-8f, 8f);
			spark.velocity = side * Main.rand.NextFloat(-2.8f, 2.8f) + forward * Main.rand.NextFloat(-0.6f, 0.8f);
			spark.scale = Main.rand.NextFloat(0.65f, 1.15f);
			spark.fadeIn = 0.35f;
		}

		public override void OnKill(int timeLeft) {
			if (Main.dedServ)
				return;

			for (int i = 0; i < 10; i++) {
				Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, i % 4 == 0 ? DustID.Shadowflame : DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity = Main.rand.NextVector2Circular(2.4f, 2.4f);
				mote.scale = 1.2f;
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Vector2 origin = texture.Size() / 2f;
			Vector2 position = Projectile.Center - Main.screenPosition;
			float time = Projectile.localAI[1];
			float pulse = 0.82f + 0.22f * System.MathF.Sin(time * 0.65f);
			Vector2 forward = Projectile.rotation.ToRotationVector2();
			Vector2 side = (Projectile.rotation + MathHelper.PiOver2).ToRotationVector2();
			position += side * System.MathF.Sin(time * 1.7f) * 0.6f;

			Main.spriteBatch.Draw(texture, position, null, Color.White, Projectile.rotation, origin, new Vector2(1f, pulse), SpriteEffects.None, 0f);

			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			Main.spriteBatch.Draw(texture, position, null, new Color(90, 230, 255) * (0.35f + pulse * 0.25f), Projectile.rotation, origin, new Vector2(1.35f, 1.7f * pulse), SpriteEffects.None, 0f);
			Main.spriteBatch.Draw(texture, position, null, new Color(245, 255, 255) * 0.55f, Projectile.rotation, origin, new Vector2(0.55f, 0.7f), SpriteEffects.None, 0f);

			for (int i = 0; i < 3; i++) {
				float seed = time * (1.9f + i * 0.7f) + i * 2.4f;
				if (System.MathF.Sin(seed) < 0.2f)
					continue;

				float reach = 5f + 7f * System.MathF.Abs(System.MathF.Sin(seed * 1.6f));
				float along = System.MathF.Sin(seed * 1.3f) * 9f;
				Vector2 sparkPos = position + forward * along + side * (i == 1 ? -reach : reach);
				Color spark = i == 2 ? new Color(230, 110, 255) : new Color(170, 255, 255);
				Main.spriteBatch.Draw(
					texture,
					sparkPos,
					null,
					spark * 0.85f,
					Projectile.rotation + System.MathF.Sin(seed) * 0.7f,
					origin,
					new Vector2(0.22f, 0.7f),
					SpriteEffects.None,
					0f);
			}

			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}
	}
}
