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
	public class RiftboundPlayer : ModPlayer
	{
		public const int ManaPerCrystal = 50;
		public const int MaxCrystals = 4;
		public const int CrystalDamage = 50;
		public const int CooldownTicks = 3 * 60;

		public bool setActive;
		public Item setItem;
		public int storedMana;
		public int cooldown;

		public override void ResetEffects() {
			setActive = false;
			setItem = null;
		}

		public override void PostUpdate() {
			if (cooldown > 0)
				cooldown--;

			if (setActive)
				return;

			storedMana = 0;
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile projectile = Main.projectile[i];
				if (projectile.active && projectile.owner == Player.whoAmI && projectile.type == ModContent.ProjectileType<RiftboundCrystal>())
					projectile.Kill();
			}
		}

		public override void OnConsumeMana(Item item, int manaConsumed) {
			if (!setActive || manaConsumed <= 0 || !IsMagic(item.DamageType))
				return;

			if (CountCrystals() >= MaxCrystals)
				return;

			storedMana += manaConsumed;
			while (storedMana >= ManaPerCrystal && CountCrystals() < MaxCrystals) {
				storedMana -= ManaPerCrystal;
				SpawnCrystal();
			}
		}

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
			if (proj.type == ModContent.ProjectileType<RiftboundCrystal>())
				return;

			if (IsMagic(proj.DamageType))
				TryRelease(target);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) {
			if (IsMagic(item.DamageType))
				TryRelease(target);
		}

		private void TryRelease(NPC target) {
			if (!setActive || cooldown > 0 || !target.active || CountCrystals() < MaxCrystals)
				return;

			cooldown = CooldownTicks;
			int type = ModContent.ProjectileType<RiftboundCrystal>();
			int damage = (int)Player.GetTotalDamage(DamageClass.Magic).ApplyTo(CrystalDamage);
			float knockback = Player.GetTotalKnockback(DamageClass.Magic).ApplyTo(3f);
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile projectile = Main.projectile[i];
				if (!projectile.active || projectile.owner != Player.whoAmI || projectile.type != type)
					continue;

				projectile.ai[0] = 1f;
				projectile.ai[2] = target.whoAmI;
				projectile.damage = damage;
				projectile.knockBack = knockback;
				projectile.friendly = true;
				projectile.timeLeft = 90;
				projectile.netUpdate = true;
			}

			if (Player.whoAmI == Main.myPlayer && !Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8, Player.Center);
		}

		private void SpawnCrystal() {
			int slot = FirstFreeSlot();
			if (slot < 0)
				return;

			float angle = MathHelper.TwoPi * slot / MaxCrystals;
			Vector2 spawn = Player.Center + angle.ToRotationVector2() * 58f;
			IEntitySource source = setItem != null
				? Player.GetSource_ItemUse(setItem)
				: Player.GetSource_Misc("Riftbound");
			CombatUtilities.SpawnOwnedProjectile(
				Player,
				source,
				spawn,
				Vector2.Zero,
				ModContent.ProjectileType<RiftboundCrystal>(),
				0,
				0f,
				0f,
				slot);
		}

		private int CountCrystals() {
			int type = ModContent.ProjectileType<RiftboundCrystal>();
			int count = 0;
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile projectile = Main.projectile[i];
				if (projectile.active && projectile.owner == Player.whoAmI && projectile.type == type && projectile.ai[0] == 0f)
					count++;
			}

			return count;
		}

		private int FirstFreeSlot() {
			int type = ModContent.ProjectileType<RiftboundCrystal>();
			bool[] used = new bool[MaxCrystals];
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile projectile = Main.projectile[i];
				if (!projectile.active || projectile.owner != Player.whoAmI || projectile.type != type || projectile.ai[0] != 0f)
					continue;

				int slot = (int)projectile.ai[1];
				if (slot >= 0 && slot < MaxCrystals)
					used[slot] = true;
			}

			for (int slot = 0; slot < MaxCrystals; slot++) {
				if (!used[slot])
					return slot;
			}

			return -1;
		}

		private static bool IsMagic(DamageClass damageClass) {
			return damageClass == DamageClass.Magic || damageClass.CountsAsClass(DamageClass.Magic);
		}
	}
}
