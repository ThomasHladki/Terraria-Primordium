using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Armor
{
	[AutoloadEquip(EquipType.Head)]
	public class RiftboundVisage : ModItem
	{
		public override void SetStaticDefaults() {
			ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
			ArmorIDs.Head.Sets.DrawHatHair[Item.headSlot] = false;
			ArmorIDs.Head.Sets.DrawFullHair[Item.headSlot] = false;
		}

		public override void SetDefaults() {
			Item.width = 40;
			Item.height = 63;
			Item.defense = 6;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 2);
		}

		public override void UpdateEquip(Player player) {
			player.statManaMax2 += 80;
			player.GetDamage(DamageClass.Magic) += 0.10f;
			player.GetCritChance(DamageClass.Magic) += 8;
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
