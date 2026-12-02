using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Materials
{
	public class AnomalousFragment : ModItem
	{
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 25;
		}

		public override void SetDefaults() {
			Item.width = 26;
			Item.height = 28;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(silver: 15);
		}

		public override void PostUpdate() {
			if (!Main.dedServ)
				Lighting.AddLight(Item.Center, 0.12f, 0.35f, 0.55f);
		}
	}
}
