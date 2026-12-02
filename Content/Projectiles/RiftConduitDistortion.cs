using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class RiftConduitDistortion : ModProjectile
	{
		private const int Radius = 76;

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
			Lighting.AddLight(Projectile.Center, 0.08f * pulse, 0.22f * pulse, 0.45f * pulse);
			if (Projectile.timeLeft % 4 == 0) {
				Dust ring = Dust.NewDustDirect(Projectile.Center, 0, 0, DustID.Shadowflame);
				ring.noGravity = true;
				ring.velocity = Main.rand.NextVector2CircularEdge(1.8f, 1.8f);
				ring.scale = 1.1f;
			}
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