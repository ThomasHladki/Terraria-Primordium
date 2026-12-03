using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Armor
{
	[AutoloadEquip(EquipType.Legs)]
	public class RiftboundLeggings : ModItem
	{
		public override void SetDefaults() {
			Item.width = 29;
			Item.height = 60;
			Item.defense = 10;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override void UpdateEquip(Player player) {
			player.GetDamage(DamageClass.Magic) += 0.05f;
			player.GetCritChance(DamageClass.Magic) += 6;
			player.moveSpeed += 0.10f;
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<AnomalousFragment>(9)
				.AddIngredient<LuminousGel>(3)
				.AddIngredient<LumenShard>(3)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
