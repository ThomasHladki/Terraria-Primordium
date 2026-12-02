using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Primordium.Content.Projectiles;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Common.Players
{
	public class AnomalousHeartPlayer : ModPlayer
	{
		public const int ActiveTicks = 8 * 60;
		public const int CooldownTicks = 25 * 60;

		private const int FragmentDamage = 22;
		private const float FragmentKnockback = 3f;
		private const float OrbitRadius = 62f;

		public bool anomalousHeart;
		public int cooldown;
		public Item heartItem;

		public override void ResetEffects() {
			anomalousHeart = false;
			heartItem = null;
		}

		public override void PostUpdate() {
			if (cooldown > 0)
				cooldown--;
		}

		public override void OnHurt(Player.HurtInfo info) {
			if (!anomalousHeart || cooldown > 0 || info.Damage <= 0 || Player.dead)
				return;

			cooldown = CooldownTicks;
			int damage = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(FragmentDamage);
			float knockback = Player.GetTotalKnockback(DamageClass.Generic).ApplyTo(FragmentKnockback);
			IEntitySource source = heartItem != null
				? Player.GetSource_Accessory(heartItem)
				: Player.GetSource_Misc("AnomalousHeart");

			for (int i = 0; i < 3; i++) {
				float angle = MathHelper.TwoPi * i / 3f;
				Vector2 spawn = Player.Center + angle.ToRotationVector2() * OrbitRadius;
				CombatUtilities.SpawnOwnedProjectile(
					Player,
					source,
					spawn,
					Vector2.Zero,
					ModContent.ProjectileType<AnomalousHeartFragment>(),
					damage,
					knockback,
					angle);
			}

			if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8, Player.Center);
		}
	}
}
