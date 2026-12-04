using System.IO;
using Microsoft.Xna.Framework;
using Primordium.Common.Utilities;
using Primordium.Content.Biomes;
using Primordium.Content.NPCs;
using Primordium.Content.Projectiles;
using Primordium.Content.Tiles.LuminousCaverns;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Primordium.Common.Systems
{
	/// <summary>
	/// Tracks the first Luminous Anomaly defeat, the post-mech omen, and the rift flash that precedes every spawn.
	/// </summary>
	public class LuminousAnomalySystem : ModSystem
	{
		public const byte NetSummon = 1;
		public const int SummonRangeTiles = 24;

		private const int MinuteTicks = 60 * 60;
		private const int OmenTicks = 30 * 60;
		private const int FlashTicks = 60;

		public static bool Downed;

		private static int arrivalTicks;
		private static bool arrivalPending;
		private static bool flashStarted;
		private static Vector2 arrivalCenter;
		private static int arrivalPlayer = -1;
		private static int ticksInBiome;

		public static bool ArrivalPending => arrivalPending;

		public override void OnWorldLoad() => ResetRuntime();

		public override void OnWorldUnload() => ResetRuntime();

		public override void SaveWorldData(TagCompound tag) {
			if (Downed)
				tag["downedLuminousAnomaly"] = true;
		}

		public override void LoadWorldData(TagCompound tag) {
			Downed = tag.ContainsKey("downedLuminousAnomaly");
		}

		public override void NetSend(BinaryWriter writer) {
			writer.Write(Downed);
			writer.Write(arrivalPending);
		}

		public override void NetReceive(BinaryReader reader) {
			Downed = reader.ReadBoolean();
			arrivalPending = reader.ReadBoolean();
		}

		public static void MarkDefeated() {
			if (Downed || Main.netMode == NetmodeID.MultiplayerClient)
				return;

			NPC.SetEventFlagCleared(ref Downed, -1);
			ticksInBiome = 0;
		}

		public static void HandleSummon(int whoAmI) {
			if (whoAmI < 0 || whoAmI >= Main.maxPlayers)
				return;

			BeginItemSummon(Main.player[whoAmI]);
		}

		public static void RequestItemSummon(Player player) {
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				ModPacket packet = ModContent.GetInstance<global::Primordium.Primordium>().GetPacket();
				packet.Write(NetSummon);
				packet.Send();
				return;
			}

			BeginItemSummon(player);
		}

		public override void PostUpdateWorld() {
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			if (arrivalTicks > 0) {
				AdvanceArrival();
				return;
			}

			AdvanceNaturalSpawn();
		}

		public static bool TryFindNearbyRift(Vector2 worldPosition, int rangeTiles, out Vector2 center) {
			center = default;
			int riftType = ModContent.TileType<DormantRift>();
			int originX = (int)(worldPosition.X / 16f);
			int originY = (int)(worldPosition.Y / 16f);
			int left = Utils.Clamp(originX - rangeTiles, 0, Main.maxTilesX - 1);
			int right = Utils.Clamp(originX + rangeTiles, 0, Main.maxTilesX - 1);
			int top = Utils.Clamp(originY - rangeTiles, 0, Main.maxTilesY - 1);
			int bottom = Utils.Clamp(originY + rangeTiles, 0, Main.maxTilesY - 1);
			int best = int.MaxValue;
			Point found = default;
			bool any = false;

			for (int x = left; x <= right; x++) {
				for (int y = top; y <= bottom; y++) {
					Tile tile = Main.tile[x, y];
					if (!tile.HasTile || tile.TileType != riftType)
						continue;

					int riftX = x - tile.TileFrameX / DormantRift.FrameStep;
					int riftY = y - tile.TileFrameY / DormantRift.FrameStep;
					int dx = riftX - originX;
					int dy = riftY - originY;
					int distance = dx * dx + dy * dy;
					if (distance >= best)
						continue;

					best = distance;
					found = new Point(riftX, riftY);
					any = true;
				}
			}

			if (!any)
				return false;

			center = new Vector2((found.X + DormantRift.Width / 2f) * 16f + 8f, (found.Y + DormantRift.Height / 2f) * 16f + 8f);
			return true;
		}

		private static void BeginItemSummon(Player player) {
			if (player == null || !player.active || Main.netMode == NetmodeID.MultiplayerClient)
				return;

			if (arrivalTicks > 0 || NPC.AnyNPCs(ModContent.NPCType<LuminousAnomaly>()))
				return;

			if (!TryFindNearbyRift(player.Center, SummonRangeTiles, out Vector2 center))
				return;

			StartArrival(center, player.whoAmI, FlashTicks);
		}

		private static void AdvanceNaturalSpawn() {
			if (Downed || !NPC.downedMechBossAny || NPC.AnyNPCs(ModContent.NPCType<LuminousAnomaly>()))
				return;

			if (!AnyLivingPlayerInBiome())
				return;

			ticksInBiome++;
			if (ticksInBiome < MinuteTicks)
				return;

			ticksInBiome = 0;
			if (!Main.rand.NextBool(100))
				return;

			if (!TryChooseRift(out Vector2 center, out int player))
				return;

			AnnounceOmen();
			StartArrival(center, player, OmenTicks);
		}

		private static void StartArrival(Vector2 center, int player, int ticks) {
			arrivalCenter = center;
			arrivalPlayer = player;
			arrivalTicks = ticks;
			flashStarted = false;
			SetPending(true);
			if (arrivalTicks <= FlashTicks)
				BeginFlash();
		}

		private static void AdvanceArrival() {
			if (!flashStarted && arrivalTicks <= FlashTicks)
				BeginFlash();

			// The boss arrives as the flash starts to fade, so the portal stays covered until it is there.
			if (flashStarted && arrivalTicks <= 8)
				SpawnBoss();

			arrivalTicks--;
			if (arrivalTicks > 0)
				return;

			flashStarted = false;
			SetPending(false);
		}

		private static void BeginFlash() {
			if (flashStarted)
				return;

			flashStarted = true;
			CombatUtilities.SpawnServerProjectile(
				new EntitySource_Misc("LuminousAnomalyRift"),
				arrivalCenter,
				Vector2.Zero,
				ModContent.ProjectileType<LuminousAnomalyRiftFlash>(),
				0,
				0f);
		}

		private static void SpawnBoss() {
			int type = ModContent.NPCType<LuminousAnomaly>();
			if (NPC.AnyNPCs(type))
				return;

			int target = LivingTarget(arrivalPlayer);
			IEntitySource source = target >= 0
				? NPC.GetBossSpawnSource(target)
				: new EntitySource_Misc("LuminousAnomaly");
			NPC.NewNPC(source, (int)arrivalCenter.X, (int)arrivalCenter.Y, type, Target: target >= 0 ? target : 255);
		}

		private static void AnnounceOmen() {
			NetworkText text = NetworkText.FromKey("Mods.Primordium.NPCs.LuminousAnomaly.Omen");
			Color color = new Color(180, 255, 255);
			if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(text.ToString(), color);
			else
				ChatHelper.BroadcastChatMessage(text, color);
		}

		private static bool TryChooseRift(out Vector2 center, out int playerIndex) {
			center = default;
			playerIndex = -1;
			float best = float.MaxValue;
			int riftType = ModContent.TileType<DormantRift>();

			for (int i = 0; i < Main.maxPlayers; i++) {
				Player player = Main.player[i];
				if (!player.active || player.dead || !player.InModBiome<LuminousCavernsBiome>())
					continue;

				if (!LuminousCavernsWorldGen.TryGetNearestRift(player.Center.ToTileCoordinates(), out DormantRiftLocation rift))
					continue;

				Tile tile = Main.tile[rift.Center.X, rift.Center.Y];
				if (!tile.HasTile || tile.TileType != riftType)
					continue;

				Vector2 riftCenter = rift.Center.ToWorldCoordinates();
				float distance = Vector2.DistanceSquared(player.Center, riftCenter);
				if (distance >= best)
					continue;

				best = distance;
				center = riftCenter;
				playerIndex = i;
			}

			return playerIndex >= 0;
		}

		private static bool AnyLivingPlayerInBiome() {
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player player = Main.player[i];
				if (player.active && !player.dead && player.InModBiome<LuminousCavernsBiome>())
					return true;
			}

			return false;
		}

		private static int LivingTarget(int preferred) {
			if (preferred >= 0 && preferred < Main.maxPlayers) {
				Player player = Main.player[preferred];
				if (player.active && !player.dead)
					return preferred;
			}

			for (int i = 0; i < Main.maxPlayers; i++) {
				Player player = Main.player[i];
				if (player.active && !player.dead)
					return i;
			}

			return -1;
		}

		private static void SetPending(bool pending) {
			arrivalPending = pending;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static void ResetRuntime() {
			Downed = false;
			arrivalTicks = 0;
			arrivalPending = false;
			flashStarted = false;
			arrivalPlayer = -1;
			ticksInBiome = 0;
		}
	}
}
