using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Biomes;
using Primordium.Content.Dusts;
using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.NPCs
{
	public class Shardling : ModNPC
	{
		private const float SpawnWeight = 0.35f;
		private const float StatScale = 1.5f;
		private const int Orbiters = 5;

		private static readonly Dictionary<int, int[]> OrbitDust = new();

		// Each shard has its own ellipse, tilt, and direction so they do not share one ring.
		private static readonly float[] OrbitSpeed = { 0.046f, -0.033f, 0.054f, -0.04f, 0.027f };
		private static readonly float[] OrbitPhase = { 0.4f, 2.1f, 3.6f, 5.0f, 1.2f };
		private static readonly float[] OrbitRadiusX = { 24f, 36f, 22f, 30f, 34f };
		private static readonly float[] OrbitRadiusY = { 14f, 24f, 30f, 16f, 22f };
		private static readonly float[] OrbitTilt = { 0.2f, 1.15f, -0.65f, 0.55f, 2.05f };

		public override void SetStaticDefaults() {
			// Same 22-frame, 60px sheet as the granite elemental so its hover and shield frames line up.
			Main.npcFrameCount[Type] = 22;

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			// GraniteFlyer is the granite elemental. Its hover, chase, and expert shield all come along.
			NPC.CloneDefaults(NPCID.GraniteFlyer);
			AIType = NPCID.GraniteFlyer;
			AnimationType = NPCID.GraniteFlyer;
			NPC.lifeMax = (int)System.Math.Round(NPC.lifeMax * StatScale);
			NPC.damage = (int)System.Math.Round(NPC.damage * StatScale);
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.Shardling.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Water || spawnInfo.Invasion || NPC.AnyNPCs(Type) || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(new LumenShardRoll());
		}

		public override void PostAI() {
			// The granite elemental drops into a shielded ball when hit in Expert. That state is ai[0] == -1.
			if (NPC.ai[0] == -1f) {
				NPC.ai[0] = 0f;
				NPC.ai[1] = 0f;
				NPC.dontTakeDamage = false;
				NPC.noGravity = true;
				if (Main.netMode != NetmodeID.MultiplayerClient)
					NPC.netUpdate = true;
			}

			if (Main.dedServ)
				return;

			Lighting.AddLight(NPC.Center, 0.16f, 0.42f, 0.5f);
			UpdateOrbit();
		}

		public override void OnKill() {
			if (!Main.dedServ)
				ReleaseOrbit(NPC.whoAmI);
		}

		private void UpdateOrbit() {
			int type = ModContent.DustType<OrbitShard>();
			if (!OrbitDust.TryGetValue(NPC.whoAmI, out int[] slots) || slots.Length != Orbiters) {
				slots = new int[Orbiters];
				for (int i = 0; i < Orbiters; i++)
					slots[i] = -1;
				OrbitDust[NPC.whoAmI] = slots;
			}

			float time = Main.GameUpdateCount + NPC.whoAmI * 40f;
			for (int i = 0; i < Orbiters; i++) {
				float angle = time * OrbitSpeed[i] + OrbitPhase[i];
				Vector2 local = new Vector2((float)System.Math.Cos(angle) * OrbitRadiusX[i], (float)System.Math.Sin(angle) * OrbitRadiusY[i]);
				Vector2 pos = NPC.Center + local.RotatedBy(OrbitTilt[i]);
				bool missing = slots[i] < 0 || slots[i] >= Main.maxDust || !Main.dust[slots[i]].active || Main.dust[slots[i]].type != type;
				if (missing) {
					Dust created = Dust.NewDustPerfect(pos, type, Vector2.Zero, 0, Color.White, 1.24f);
					created.color = Color.White;
					slots[i] = created.dustIndex;
				}

				Dust dust = Main.dust[slots[i]];
				dust.position = pos;
				dust.velocity = Vector2.Zero;
				dust.alpha = 0;
				dust.scale = 1.24f;
				dust.color = Color.White;
				dust.noLight = true;
			}
		}

		private static void ReleaseOrbit(int whoAmI) {
			if (!OrbitDust.TryGetValue(whoAmI, out int[] slots))
				return;

			int type = ModContent.DustType<OrbitShard>();
			foreach (int slot in slots) {
				if (slot < 0 || slot >= Main.maxDust)
					continue;

				Dust dust = Main.dust[slot];
				if (dust.active && dust.type == type)
					dust.active = false;
			}

			OrbitDust.Remove(whoAmI);
		}

		// Each stack size from 0 through 3 is equally likely. Zero drops nothing.
		private class LumenShardRoll : IItemDropRule
		{
			public List<IItemDropRuleChainAttempt> ChainedRules { get; } = new();

			public bool CanDrop(DropAttemptInfo info) => true;

			public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
				int amount = info.rng.Next(4);
				if (amount > 0)
					CommonCode.DropItem(info, ModContent.ItemType<LumenShard>(), amount);

				return new ItemDropAttemptResult { State = ItemDropAttemptResultState.Success };
			}

			public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
				int item = ModContent.ItemType<LumenShard>();
				float each = 0.25f * ratesInfo.parentDroprateChance;
				drops.Add(new DropRateInfo(item, 1, 1, each, ratesInfo.conditions));
				drops.Add(new DropRateInfo(item, 2, 2, each, ratesInfo.conditions));
				drops.Add(new DropRateInfo(item, 3, 3, each, ratesInfo.conditions));
			}
		}
	}
}
