using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class AnomalysEdgeFragment : ModProjectile
	{
		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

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
			Projectile.velocity.Y += 0.12f;
			float pulse = 0.75f + 0.3f * MathF.Sin(Projectile.localAI[0] + Projectile.whoAmI * 0.8f);
			Projectile.localAI[0] += 0.65f;
			Projectile.scale = pulse;
			if (Main.dedServ)
				return;

			Lighting.AddLight(Projectile.Center, 0.15f * pulse, 0.45f * pulse, 0.6f * pulse);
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