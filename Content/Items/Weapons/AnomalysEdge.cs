using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Weapons
{
	public class AnomalysEdge : ModItem
	{
		public override void SetDefaults() {
			Item.width = 52;
			Item.height = 52;
			Item.damage = 61;
			Item.DamageType = DamageClass.Melee;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.knockBack = 6.5f;
			Item.autoReuse = true;
			Item.scale = 1.05f;
			Item.UseSound = SoundID.Item1;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 3, silver: 50);
		}
	}
}