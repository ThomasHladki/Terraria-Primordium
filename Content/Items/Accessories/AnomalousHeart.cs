using Primordium.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Accessories
{
	public class AnomalousHeart : ModItem
	{
		public override void SetDefaults() {
			Item.width = 30;
			Item.height = 32;
			Item.accessory = true;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 2, silver: 50);
		}

		public override void UpdateAccessory(Player player, bool hideVisual) {
			AnomalousHeartPlayer heart = player.GetModPlayer<AnomalousHeartPlayer>();
			heart.anomalousHeart = true;
			heart.heartItem = Item;
		}
	}
}
