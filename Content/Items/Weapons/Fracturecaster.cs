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
			Item.width = 92;
			Item.height = 32;
			Item.damage = 52;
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

		public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
			player.GetModPlayer<AnomalyWeaponPlayer>().OnFracturecasterShot(ref type);
		}
	}
}