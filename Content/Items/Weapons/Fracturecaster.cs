using Microsoft.Xna.Framework;
using Primordium.Common.Players;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Weapons
{
	public class Fracturecaster : ModItem
	{
		public override void SetDefaults() {
			Item.width = 64;
			Item.height = 22;
			Item.damage = 37;
			Item.DamageType = DamageClass.Ranged;
			Item.useTime = 9;
			Item.useAnimation = 24;
			Item.reuseDelay = 4;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.knockBack = 2.5f;
			Item.noMelee = true;
			Item.autoReuse = true;
			Item.shoot = ProjectileID.Bullet;
			Item.shootSpeed = 12.5f;
			Item.useAmmo = AmmoID.Bullet;
			Item.UseSound = SoundID.Item11;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 3, silver: 50);
		}

		public override Vector2? HoldoutOffset() => new Vector2(-8f, 0f);

		public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
			player.GetModPlayer<AnomalyWeaponPlayer>().OnFracturecasterShot(ref type);
			if (velocity.LengthSquared() < 0.001f)
				return;

			// Grip sits near the hands. The muzzle is the right edge of the 64px sprite.
			Vector2 muzzleOffset = Vector2.Normalize(velocity) * 46f;
			if (Collision.CanHit(position, 0, 0, position + muzzleOffset, 0, 0))
				position += muzzleOffset;
		}
	}
}