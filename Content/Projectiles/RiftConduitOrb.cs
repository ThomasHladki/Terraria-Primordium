using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Primordium.Common.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class RiftConduitOrb : ModProjectile
	{
		private const float TwinOffset = 16f;
		private const float SpiralSpeed = 0.22f;

		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

		public override void SetDefaults() {
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 180;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
		}

		public override void AI() {
			Projectile.ai[1]++;
			Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX);
			Vector2 side = forward.RotatedBy(MathHelper.PiOver2);
			float wobble = (Projectile.ai[1] * SpiralSpeed) + (Projectile.ai[0] * MathHelper.Pi);
			Projectile.Center += side * System.MathF.Sin(wobble) * TwinOffset * 0.12f;

			Projectile.rotation += 0.18f;
			if (Main.dedServ)
				return;

			float pulse = 0.65f + 0.35f * System.MathF.Abs(System.MathF.Sin(Projectile.ai[1] * 0.45f));
			Lighting.AddLight(Projectile.Center, 0.08f + pulse * 0.12f, 0.28f + pulse * 0.35f, 0.45f + pulse * 0.4f);
			if (Main.rand.NextBool(2)) {
				Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity = Projectile.velocity * -0.05f + Main.rand.NextVector2Circular(0.6f, 0.6f);
				mote.scale = 0.7f + pulse * 0.35f;
				mote.color = Color.Lerp(new Color(80, 230, 255), new Color(190, 255, 255), pulse);
			}
			if (Main.rand.NextBool(5)) {
				Dust spark = Dust.NewDustDirect(Projectile.Center, 0, 0, DustID.Shadowflame);
				spark.noGravity = true;
				spark.velocity = Main.rand.NextVector2Circular(1.6f, 1.6f);
				spark.scale = 0.7f;
			}
		}

		public override bool PreDraw(ref Color lightColor) {
			Texture2D texture = TextureAssets.Projectile[Type].Value;
			Rectangle frame = texture.Frame(1, Main.projFrames[Type]);
			Vector2 origin = frame.Size() / 2f;
			Vector2 position = Projectile.Center - Main.screenPosition;
			float pulse = 0.88f + 0.14f * System.MathF.Sin(Projectile.ai[1] * 0.5f);
			float flicker = 0.75f + 0.25f * System.MathF.Abs(System.MathF.Sin(Projectile.ai[1] * 1.3f));

			Main.spriteBatch.Draw(texture, position, frame, new Color(210, 255, 255, 220), Projectile.rotation, origin, pulse, SpriteEffects.None, 0f);

			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			Main.spriteBatch.Draw(texture, position, frame, new Color(90, 230, 255) * (0.28f + flicker * 0.22f), Projectile.rotation, origin, pulse * 1.28f, SpriteEffects.None, 0f);
			Main.spriteBatch.Draw(texture, position, frame, new Color(245, 255, 255) * (0.35f * flicker), -Projectile.rotation * 0.5f, origin, pulse * 0.62f, SpriteEffects.None, 0f);
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Collapse();

		public override bool OnTileCollide(Vector2 oldVelocity) {
			Collapse();
			return false;
		}

		private void Collapse() {
			if (Projectile.localAI[0] == 1f)
				return;

			Projectile.localAI[0] = 1f;
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile other = Main.projectile[i];
				if (!other.active || other.whoAmI == Projectile.whoAmI || other.owner != Projectile.owner || other.type != Type)
					continue;
				if (other.Distance(Projectile.Center) < 48f)
					other.Kill();
			}

			Projectile.Kill();
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile zone = Main.projectile[i];
				if (zone.active && zone.owner == Projectile.owner && zone.type == ModContent.ProjectileType<RiftConduitDistortion>() && zone.Distance(Projectile.Center) < 48f)
					return;
			}

			int damage = System.Math.Max(1, (int)(Projectile.damage * 0.7f));
			CombatUtilities.SpawnOwnedProjectile(
				Main.player[Projectile.owner],
				Projectile.GetSource_FromThis(),
				Projectile.Center,
				Vector2.Zero,
				ModContent.ProjectileType<RiftConduitDistortion>(),
				damage,
				Projectile.knockBack);

			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.45f, Pitch = -0.1f }, Projectile.Center);
		}
	}
}