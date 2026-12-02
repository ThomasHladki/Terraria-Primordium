using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class AnomalysEdgeFragment : ModProjectile
	{
		public override void SetDefaults() {
			Projectile.width = 14;
			Projectile.height = 14;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = 3;
			Projectile.timeLeft = 22;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
		}

		public override void AI() {
			Projectile.rotation += 0.45f * Projectile.direction;
			Projectile.velocity.Y += 0.12f;
			if (Main.dedServ)
				return;

			if (Main.rand.NextBool(2)) {
				Dust shard = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch, newColor: new Color(150, 220, 255));
				shard.noGravity = true;
				shard.velocity *= 0.2f;
				shard.scale = 0.9f;
			}
		}

		public override void OnKill(int timeLeft) {
			if (Main.dedServ)
				return;

			for (int i = 0; i < 5; i++) {
				Dust shard = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, i % 2 == 0 ? DustID.Shadowflame : DustID.IceTorch);
				shard.noGravity = true;
				shard.velocity = Main.rand.NextVector2Circular(2f, 2f);
			}
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}
}