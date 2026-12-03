using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Biomes;
using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.NPCs
{
	// Segments are the supplied worm, split and scaled down. The sheet faces up because worm AI rotates that edge along the velocity.
	public class RiftDevourerHead : ModNPC
	{
		private const float SpawnWeight = 0.1f;
		private const float MaxSpeed = 5.5f;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 1;
		}

		public override void SetDefaults() {
			NPC.width = 32;
			NPC.height = 32;
			NPC.aiStyle = NPCAIStyleID.Worm;
			NPC.damage = 64;
			NPC.defense = 22;
			NPC.lifeMax = 400;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath5;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.knockBackResist = 0f;
			NPC.behindTiles = true;
			NPC.netAlways = true;
			NPC.npcSlots = 3f;
			NPC.value = Item.buyPrice(silver: 12);
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
            NPC.scale = 0.8f;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
			NPC.damage = (int)(NPC.damage * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.RiftDevourerHead.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (!Main.hardMode || spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void AI() {
			// Slot 0 is a real NPC. Vanilla only copies ai[3] into realLife when it is greater than 0.
			NPC.realLife = NPC.whoAmI;
			NPC.ai[3] = NPC.whoAmI;
			if (NPC.ai[0] == 0f && Main.netMode != NetmodeID.MultiplayerClient)
				SpawnBody();

			Player player = Main.player[NPC.target];
			if (player.dead || player.position.Y < Main.worldSurface * 16.0)
				NPC.EncourageDespawn(180);

			if (NPC.velocity.LengthSquared() > MaxSpeed * MaxSpeed)
				NPC.velocity = Vector2.Normalize(NPC.velocity) * MaxSpeed;

			LightSegment(NPC);
		}

		public override bool CheckDead() {
			int next = (int)NPC.ai[0];
			for (int guard = 0; guard < 40 && next > 0 && next < Main.maxNPCs; guard++) {
				NPC segment = Main.npc[next];
				int after = (int)segment.ai[0];
				if (segment.realLife == NPC.whoAmI) {
					segment.life = 0;
					segment.HitEffect();
					segment.active = false;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.SyncNPC, number: next);
				}

				next = after;
			}

			return true;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LumenShard>(), 1, 1, 3));
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousGel>(), 2, 1, 2));
		}

		public override Color? GetAlpha(Color drawColor) => Color.White;

		private void SpawnBody() {
			NPC.ai[3] = NPC.whoAmI;
			NPC.realLife = NPC.whoAmI;
			int previous = NPC.whoAmI;
			int bodies = Main.rand.Next(6, 10);
			for (int i = 0; i < bodies; i++)
				previous = Attach(ModContent.NPCType<RiftDevourerBody>(), previous);

			Attach(ModContent.NPCType<RiftDevourerTail>(), previous);
			NPC.netUpdate = true;
		}

		private int Attach(int type, int previous) {
			int index = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, type);
			if (index < 0 || index >= Main.maxNPCs || !Main.npc[index].active)
				return previous;

			NPC segment = Main.npc[index];
			segment.ai[3] = NPC.whoAmI;
			segment.realLife = NPC.whoAmI;
			segment.ai[1] = previous;
			segment.netUpdate = true;
			Main.npc[previous].ai[0] = index;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncNPC, number: index);

			return index;
		}

		internal static void LightSegment(NPC npc) {
			if (!Main.dedServ)
				Lighting.AddLight(npc.Center, 0.16f, 0.42f, 0.62f);
		}
	}

	public class RiftDevourerBody : ModNPC
	{
		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 1;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Hide = true
			});
		}

		public override void SetDefaults() {
			NPC.width = 32;
			NPC.height = 32;
			NPC.aiStyle = NPCAIStyleID.Worm;
			NPC.damage = 42;
			NPC.defense = 34;
			NPC.lifeMax = 540;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath5;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.knockBackResist = 0f;
			NPC.behindTiles = true;
			NPC.netAlways = true;
			NPC.dontCountMe = true;
		}

		public override void AI() {
			RiftDevourerSegment.DropIfDetached(NPC);
			if (!NPC.active)
				return;

			RiftDevourerSegment.ShareHeadLife(NPC);
			RiftDevourerHead.LightSegment(NPC);
		}

		public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

		public override Color? GetAlpha(Color drawColor) => Color.White;

		public override float SpawnChance(NPCSpawnInfo spawnInfo) => 0f;
	}

	public class RiftDevourerTail : ModNPC
	{
		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 1;
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Hide = true
			});
		}

		public override void SetDefaults() {
			NPC.width = 32;
			NPC.height = 32;
			NPC.aiStyle = NPCAIStyleID.Worm;
			NPC.damage = 34;
			NPC.defense = 22;
			NPC.lifeMax = 540;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath5;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.knockBackResist = 0f;
			NPC.behindTiles = true;
			NPC.netAlways = true;
			NPC.dontCountMe = true;
		}

		public override void AI() {
			RiftDevourerSegment.DropIfDetached(NPC);
			if (!NPC.active)
				return;

			RiftDevourerSegment.ShareHeadLife(NPC);
			RiftDevourerHead.LightSegment(NPC);
		}

		public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

		public override Color? GetAlpha(Color drawColor) => Color.White;

		public override float SpawnChance(NPCSpawnInfo spawnInfo) => 0f;
	}

	internal static class RiftDevourerSegment
	{
		public static void ShareHeadLife(NPC npc) {
			int headIndex = (int)npc.ai[3];
			if (headIndex < 0 || headIndex >= Main.maxNPCs || headIndex == npc.whoAmI)
				return;

			NPC head = Main.npc[headIndex];
			if (!head.active || head.life <= 0)
				return;

			npc.realLife = head.whoAmI;
			npc.life = head.life;
			npc.lifeMax = head.lifeMax;
		}

		public static void DropIfDetached(NPC npc) {
			int previous = (int)npc.ai[1];
			if (previous >= 0 && previous < Main.maxNPCs && Main.npc[previous].active && Main.npc[previous].aiStyle == npc.aiStyle)
				return;

			npc.life = 0;
			npc.HitEffect();
			npc.active = false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI);
		}
	}
}
