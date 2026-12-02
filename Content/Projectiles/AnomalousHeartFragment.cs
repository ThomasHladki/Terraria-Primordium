using Microsoft.Xna.Framework;
using Primordium.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class AnomalousHeartFragment : ModProjectile
	{
		private const float OrbitRadius = 62f;
		private const float OrbitStep = 0.04f;

		public override void SetStaticDefaults() {
			Main.projFrames[Type] = 1;
		}

		public override void SetDefaults() {
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = AnomalousHeartPlayer.ActiveTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI() {
			Player player = Main.player[Projectile.owner];
			if (!player.active || player.dead) {
				Projectile.Kill();
				return;
			}

			Projectile.ai[1] += OrbitStep;
			float angle = Projectile.ai[0] + Projectile.ai[1];
			Projectile.Center = player.Center + angle.ToRotationVector2() * OrbitRadius;
			Projectile.rotation += 0.18f;
			Projectile.velocity = Vector2.Zero;

			if (Main.dedServ)
				return;

			Lighting.AddLight(Projectile.Center, 0.05f, 0.22f, 0.32f);
			if (Projectile.timeLeft % 6 != 0)
				return;

			Dust spark = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch, newColor: new Color(140, 230, 255));
			spark.noGravity = true;
			spark.velocity *= 0.15f;
			spark.scale = 0.85f;
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}
}
