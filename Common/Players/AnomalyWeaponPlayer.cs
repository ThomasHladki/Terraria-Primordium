using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Primordium.Content.Items.Weapons;
using Primordium.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace Primordium.Common.Players
{
	public class AnomalyWeaponPlayer : ModPlayer
	{
		private int edgeSwingCounter;
		private int lastItemAnimation = -1;
		private int fractureShots;

		public override void PostUpdate() {
			TrackAnomalysEdgeSwings();
		}

		private void TrackAnomalysEdgeSwings() {
			int edge = ModContent.ItemType<AnomalysEdge>();
			if (Player.HeldItem.type != edge) {
				lastItemAnimation = -1;
				return;
			}

			// Autoswing restarts the swing in the same tick it ends, so the animation never sits at 0.
			if (Player.itemAnimation > lastItemAnimation) {
				edgeSwingCounter++;
				if (edgeSwingCounter % 3 == 0)
					FireEdgeFragments();
			}

			lastItemAnimation = Player.itemAnimation;
		}

		private void FireEdgeFragments() {
			Vector2 toMouse = Main.MouseWorld - Player.Center;
			if (toMouse.LengthSquared() < 1f)
				toMouse = Player.direction * Vector2.UnitX;

			float baseAngle = toMouse.ToRotation();
			int damage = Player.GetWeaponDamage(Player.HeldItem);
			float knockback = Player.GetWeaponKnockback(Player.HeldItem, Player.HeldItem.knockBack);
			var source = Player.GetSource_ItemUse(Player.HeldItem);
			Vector2 spawn = Player.MountedCenter + toMouse.SafeNormalize(Vector2.UnitX) * 28f;

			for (int i = 0; i < 5; i++) {
				float angle = baseAngle + MathHelper.Lerp(-0.55f, 0.55f, i / 4f);
				Vector2 velocity = angle.ToRotationVector2() * Main.rand.NextFloat(8.5f, 10.5f);
				int shotDamage = System.Math.Max(1, (int)(damage * 0.42f));
				CombatUtilities.SpawnOwnedProjectile(Player, source, spawn, velocity, ModContent.ProjectileType<AnomalysEdgeFragment>(), shotDamage, knockback * 0.35f);
			}
		}

		public void OnFracturecasterShot(ref int type) {
			fractureShots++;
			if (fractureShots % 3 != 0)
				return;

			type = ModContent.ProjectileType<FracturecasterRound>();
		}
	}
}