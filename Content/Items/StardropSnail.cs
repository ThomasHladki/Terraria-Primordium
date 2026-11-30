using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items
{
	public class StardropSnail : ModItem
	{
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 5;
		}

		public override void SetDefaults() {
			Item.CloneDefaults(ItemID.GlowingSnail);
			Item.makeNPC = ModContent.NPCType<NPCs.StardropSnail>();
			Item.bait = 15;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 5);
		}
	}
}
