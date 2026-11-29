using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items
{
	public class Lumenfly : ModItem
	{
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 5;
		}

		public override void SetDefaults() {
			Item.CloneDefaults(ItemID.Firefly);
			Item.makeNPC = ModContent.NPCType<NPCs.Lumenfly>();
			Item.bait = 30;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 10);
		}
	}
}
