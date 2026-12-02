using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class RiftConduitDistortion : ModProjectile
	{
		private const int Radius = 76;

		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

		public override void SetDefaults() {
			Projectile.width = Radius * 2;
			Projectile.height = Radius * 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 42;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 14;
		}

		public override void AI() {
			Projectile.velocity = Vector2.Zero;
			Projectile.rotation += 0.08f;
			if (Main.dedServ)
				return;

			float pulse = 1f + System.MathF.Sin(Projectile.timeLeft * 0.3f) * 0.2f;
			Lighting.AddLight(Projectile.Center, 0.08f * pulse, 0.28f * pulse, 0.5f * pulse);
			if (Projectile.timeLeft % 3 == 0) {
				Dust ring = Dust.NewDustDirect(Projectile.Center, 0, 0, DustID.IceTorch);
				ring.noGravity = true;
				ring.velocity = Main.rand.NextVector2CircularEdge(2.2f, 2.2f);
				ring.scale = 1.05f;
				ring.color = new Color(120, 240, 255);
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle frame = texture.Frame(1, Main.projFrames[Type]);
			Vector2 origin = frame.Size() / 2f;
			Vector2 position = Projectile.Center - Main.screenPosition;
			float pulse = 0.92f + 0.12f * System.MathF.Sin(Projectile.timeLeft * 0.45f);

			Main.spriteBatch.Draw(texture, position, frame, new Color(180, 245, 255, 210), Projectile.rotation, origin, pulse, SpriteEffects.None, 0f);

			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			Main.spriteBatch.Draw(texture, position, frame, new Color(70, 220, 255) * 0.45f, -Projectile.rotation, origin, pulse * 1.18f, SpriteEffects.None, 0f);
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			Vector2 center = Projectile.Center;
			float x = System.Math.Clamp(center.X, targetHitbox.Left, targetHitbox.Right);
			float y = System.Math.Clamp(center.Y, targetHitbox.Top, targetHitbox.Bottom);
			return Vector2.Distance(center, new Vector2(x, y)) <= Radius;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
			// local immunity keeps the zone from machine-gunning a single target.
		}
	}
}