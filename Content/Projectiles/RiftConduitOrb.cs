using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	public class RiftConduitOrb : ModProjectile
	{
		private const float TwinOffset = 16f;
		private const float SpiralSpeed = 0.22f;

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

			Lighting.AddLight(Projectile.Center, 0.1f, 0.35f, 0.5f);
			if (Main.rand.NextBool(3)) {
				Dust mote = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Shadowflame);
				mote.noGravity = true;
				mote.velocity *= 0.2f;
				mote.scale = 0.85f;
			}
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

		public override Color? GetAlpha(Color lightColor) => new Color(210, 255, 255, 220);
	}
}