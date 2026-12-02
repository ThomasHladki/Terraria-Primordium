using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Primordium.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Weapons
{
	public class RiftConduit : ModItem
	{
		public override void SetStaticDefaults() {
			Item.staff[Type] = true;
		}

		public override void SetDefaults() {
			Item.DefaultToStaff(ModContent.ProjectileType<RiftConduitOrb>(), 8f, 26, 12);
			Item.damage = 33;
			Item.knockBack = 3.5f;
			Item.mana = 11;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 3, silver: 50);
			Item.UseSound = SoundID.Item93;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
			for (int twin = 0; twin < 2; twin++) {
				CombatUtilities.SpawnOwnedProjectile(
					player,
					source,
					position,
					velocity,
					type,
					damage,
					knockback,
					twin);
			}

			return false;
		}
	}
}