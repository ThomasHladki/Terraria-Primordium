using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// Short-lived shards from Fracturecaster crystal rounds. They dissipate quickly so they cannot blanket the screen.
	/// </summary>
	public class FracturecasterShard : ModProjectile
	{
		private const float MaxTravel = 72f;

		public override void SetDefaults() {
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 14;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI() {
			Projectile.localAI[0] += Projectile.velocity.Length();
			if (Projectile.localAI[0] >= MaxTravel) {
				Projectile.Kill();
				return;
			}

			Projectile.velocity *= 0.94f;
			Projectile.rotation += 0.3f;
			if (Main.dedServ)
				return;

			Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch);
			mote.noGravity = true;
			mote.velocity *= 0.1f;
			mote.scale = 0.8f;
		}

		public override Color? GetAlpha(Color lightColor) => Color.White;
	}
}