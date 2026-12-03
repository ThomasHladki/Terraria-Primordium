using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class RiftboundCrystal : ModProjectile
	{
		private const float OrbitRadius = 58f;

		private static readonly float[] OrbitSteps = { 0.022f, 0.034f, 0.049f, 0.066f };

		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

		public override void SetDefaults() {
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 60 * 60;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void AI() {
			Player player = Main.player[Projectile.owner];
			bool homing = Projectile.ai[0] >= 1f;
			if (!homing && (!player.active || player.dead)) {
				Projectile.Kill();
				return;
			}

			if (!homing) {
				Projectile.friendly = false;
				Projectile.velocity = Vector2.Zero;
				int slot = (int)MathHelper.Clamp((float)System.Math.Round(Projectile.ai[1]), 0f, OrbitSteps.Length - 1);
				Projectile.ai[1] = slot;
				float angle = slot * MathHelper.TwoPi / OrbitSteps.Length + Projectile.localAI[0];
				Projectile.localAI[0] += OrbitSteps[slot];
				Projectile.Center = player.Center + angle.ToRotationVector2() * OrbitRadius;
				Projectile.rotation += 0.08f + slot * 0.03f;
				float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * (3.4f + slot * 0.8f) + slot);
				Projectile.scale = 0.82f + pulse * 0.42f;
			}
			else {
				Projectile.friendly = true;
				NPC target = Main.npc[(int)Projectile.ai[2]];
				if (!target.active) {
					Projectile.Kill();
					return;
				}

				Vector2 toTarget = target.Center - Projectile.Center;
				if (toTarget.LengthSquared() < 18f * 18f) {
					Projectile.Kill();
					return;
				}

				toTarget.Normalize();
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget * 14f, 0.25f);
				Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
				Projectile.scale = 1f;
			}

			if (Main.dedServ)
				return;

			float glow = 0.65f + 0.35f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f + Projectile.ai[1]);
			Lighting.AddLight(Projectile.Center, 0.12f * glow, 0.4f * glow, 0.62f * glow);
			if (Projectile.timeLeft % 5 != 0)
				return;

			Dust spark = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch, newColor: new Color(140, 230, 255));
			spark.noGravity = true;
			spark.velocity *= 0.2f;
			spark.scale = 0.8f;
		}

		public override void OnKill(int timeLeft) {
			if (Main.dedServ || Projectile.ai[0] < 1f)
				return;

			for (int i = 0; i < 8; i++) {
				Dust burst = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, i % 2 == 0 ? DustID.IceTorch : DustID.Shadowflame);
				burst.noGravity = true;
				burst.velocity = Main.rand.NextVector2Circular(3f, 3f);
			}
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}
}
