using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class FracturecasterRound : ModProjectile
	{
		public override void SetDefaults() {
			Projectile.width = 24;
			Projectile.height = 7;
			Projectile.scale = 0.6f;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 360;
			Projectile.tileCollide = true;
			Projectile.extraUpdates = 1;
		}

		public override void AI() {
			if (Projectile.velocity.LengthSquared() > 0.01f)
				Projectile.rotation = Projectile.velocity.ToRotation();
			if (Main.dedServ)
				return;

			Lighting.AddLight(Projectile.Center, 0.12f, 0.45f, 0.55f);
			if (Main.rand.NextBool(3)) {
				Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity *= 0.15f;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Burst();

		public override void OnKill(int timeLeft) {
			if (Projectile.timeLeft > 5)
				Burst();
		}

		public override bool OnTileCollide(Vector2 oldVelocity) {
			Burst();
			return false;
		}

		private void Burst() {
			if (Projectile.localAI[0] == 1f)
				return;

			Projectile.localAI[0] = 1f;
			Vector2 travel = Projectile.velocity;
			if (travel.LengthSquared() < 0.01f)
				travel = Projectile.oldVelocity;
			float angle = travel.ToRotation();
			Projectile.tileCollide = false;
			Projectile.velocity = Vector2.Zero;
			Projectile.timeLeft = 2;

			if (Main.netMode != NetmodeID.MultiplayerClient) {
				int damage = System.Math.Max(1, (int)(Projectile.damage * 0.34f));
				Vector2 center = Projectile.Center;
				for (int i = 0; i < 4; i++) {
					float spread = MathHelper.Lerp(-0.45f, 0.45f, i / 3f);
					Vector2 velocity = (angle + spread).ToRotationVector2() * Main.rand.NextFloat(5.5f, 7.5f);
					CombatUtilities.SpawnOwnedProjectile(
						Main.player[Projectile.owner],
						Projectile.GetSource_FromThis(),
						center,
						velocity,
						ModContent.ProjectileType<FracturecasterShard>(),
						damage,
						Projectile.knockBack * 0.3f);
				}
			}

			if (Main.dedServ)
				return;

			SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.5f, Pitch = 0.35f }, Projectile.Center);
			for (int i = 0; i < 10; i++) {
				Dust shard = Dust.NewDustDirect(Projectile.Center, 0, 0, DustID.IceTorch, newColor: new Color(200, 140, 255));
				shard.noGravity = true;
				shard.velocity = Main.rand.NextVector2Circular(3.2f, 3.2f);
			}
		}
	}
}