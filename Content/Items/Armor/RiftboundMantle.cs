using Primordium.Common.Players;
using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Armor
{
	[AutoloadEquip(EquipType.Body)]
	public class RiftboundMantle : ModItem
	{
		public override void SetDefaults() {
			Item.width = 46;
			Item.height = 72;
			Item.defense = 14;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override void UpdateEquip(Player player) {
			player.GetDamage(DamageClass.Magic) += 0.08f;
			player.manaCost -= 0.10f;
		}

		public override bool IsArmorSet(Item head, Item body, Item legs) {
			return head.type == ModContent.ItemType<RiftboundVisage>() && legs.type == ModContent.ItemType<RiftboundLeggings>();
		}

		public override void UpdateArmorSet(Player player) {
			player.setBonus = Language.GetTextValue("Mods.Primordium.SetBonuses.Riftbound");
			player.GetModPlayer<RiftboundPlayer>().setActive = true;
			player.GetModPlayer<RiftboundPlayer>().setItem = Item;
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient<AnomalousFragment>(15)
				.AddIngredient<LumenShard>(5)
				.AddIngredient<LuminousGel>(4)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
