using Microsoft.Xna.Framework;
using Primordium.Common.Systems;
using Primordium.Content.Items.Materials;
using Primordium.Content.NPCs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Primordium.Content.Items.Consumables
{
	public class RiftResonator : ModItem
	{
		public override string Texture => "Primordium/Content/Items/Materials/RiftResonator";

		private static int lastRiftWarning;

		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 3;
		}

		public override void SetDefaults() {
			Item.width = 26;
			Item.height = 28;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 45;
			Item.useAnimation = 45;
			Item.useTurn = true;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 2);
			Item.UseSound = SoundID.Item4;
		}

		public override bool CanUseItem(Player player) {
			if (NPC.AnyNPCs(ModContent.NPCType<LuminousAnomaly>()) || LuminousAnomalySystem.ArrivalPending)
				return false;

			if (LuminousAnomalySystem.TryFindNearbyRift(player.Center, LuminousAnomalySystem.SummonRangeTiles, out _))
				return true;

			if (player.whoAmI == Main.myPlayer && Main.GameUpdateCount - lastRiftWarning > 60) {
				lastRiftWarning = (int)Main.GameUpdateCount;
				Main.NewText(Language.GetTextValue("Mods.Primordium.Items.RiftResonator.NotNearRift"), new Color(90, 210, 220));
			}

			return false;
		}

		public override bool? UseItem(Player player) {
			if (player.whoAmI != Main.myPlayer)
				return true;

			SoundEngine.PlaySound(SoundID.Roar, player.position);
			LuminousAnomalySystem.RequestItemSummon(player);
			return true;
		}

		public override void AddRecipes() {
			CreateRecipe()
				.AddIngredient(ItemID.HallowedBar, 3)
				.AddIngredient<LuminousGel>(5)
				.AddIngredient<LumenShard>(3)
				.AddIngredient(ItemID.SoulofNight, 10)
				.AddTile(TileID.MythrilAnvil)
				.Register();
		}
	}
}
