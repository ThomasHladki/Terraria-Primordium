using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Biomes;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Primordium.Content.Items.Materials;


namespace Primordium.Content.NPCs
{
	public class LuminousSkeleton : ModNPC
	{
		private const float SpawnWeight = 0.35f;

		public override void SetStaticDefaults() {
			// The sheet is the vanilla skeleton layout: 15 frames, each 56 pixels tall.
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.Skeleton];

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			NPC.CloneDefaults(NPCID.Skeleton);
			AIType = NPCID.Skeleton;
			AnimationType = NPCID.Skeleton;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
            NPC.lifeMax = 60;
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.LuminousSkeleton.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForNPCID(NPCID.Skeleton, false))
			{
				npcLoot.Add(rule);
			}

			npcLoot.Add(ItemDropRule.Common(ItemID.Bone, 3, 1, 3));
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousGel>(), 3, 1, 3));
		}

		public override void PostAI() {
			if (!Main.dedServ)
				Lighting.AddLight(NPC.Center, 0.3f, 0.75f, 0.9f);
		}

		public override Color? GetAlpha(Color drawColor) => Color.White;
	}
}
