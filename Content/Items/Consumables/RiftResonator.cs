using Microsoft.Xna.Framework;
using Primordium.Content.Items.Materials;
using Primordium.Content.NPCs;
using Primordium.Content.Tiles.LuminousCaverns;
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

		private const int RiftRangeTiles = 24;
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
			if (NPC.AnyNPCs(ModContent.NPCType<LuminousAnomaly>()))
				return false;

			if (NearDormantRift(player))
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
			int type = ModContent.NPCType<LuminousAnomaly>();
			if (Main.netMode != NetmodeID.MultiplayerClient)
				NPC.SpawnOnPlayer(player.whoAmI, type);
			else
				NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);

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

		private static bool NearDormantRift(Player player) {
			int rift = ModContent.TileType<DormantRift>();
			int centerX = (int)(player.Center.X / 16f);
			int centerY = (int)(player.Center.Y / 16f);
			int left = Utils.Clamp(centerX - RiftRangeTiles, 0, Main.maxTilesX - 1);
			int right = Utils.Clamp(centerX + RiftRangeTiles, 0, Main.maxTilesX - 1);
			int top = Utils.Clamp(centerY - RiftRangeTiles, 0, Main.maxTilesY - 1);
			int bottom = Utils.Clamp(centerY + RiftRangeTiles, 0, Main.maxTilesY - 1);
			for (int x = left; x <= right; x++) {
				for (int y = top; y <= bottom; y++) {
					Tile tile = Main.tile[x, y];
					if (tile.HasTile && tile.TileType == rift)
						return true;
				}
			}

			return false;
		}
	}
}
