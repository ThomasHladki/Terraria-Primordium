using Primordium.Content.Items.Accessories;
using Primordium.Content.Items.Materials;
using Primordium.Content.Items.Placeable;
using Primordium.Content.Items.Weapons;
using Primordium.Content.NPCs;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Consumables
{
	public class LuminousAnomalyBag : ModItem
	{
		public override void SetStaticDefaults() {
			ItemID.Sets.BossBag[Type] = true;
			Item.ResearchUnlockCount = 3;
		}

		public override void SetDefaults() {
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.width = 32;
			Item.height = 32;
			Item.rare = ItemRarityID.Expert;
			Item.expert = true;
		}

		public override bool CanRightClick() => true;

		public override void ModifyItemLoot(ItemLoot itemLoot) {
			itemLoot.Add(ItemDropRule.CoinsBasedOnNPCValue(ModContent.NPCType<LuminousAnomaly>()));
			itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<LumenShard>(), 1, 8, 14));
			itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<AnomalousFragment>(), 1, 16, 27));
			itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<AnomalysEdge>(), 3));
			itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<Fracturecaster>(), 3));
			itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<RiftConduit>(), 3));
			itemLoot.Add(new CommonDrop(ModContent.ItemType<AnomalousHeart>(), 100, 1, 1, 15));
		}
	}
}