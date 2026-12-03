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
	public class LumenSlime : ModNPC
	{
		private const float SpawnWeight = 0.35f;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.BlueSlime];
		}

		public override void SetDefaults() {
			NPC.CloneDefaults(NPCID.JungleSlime);
			// JungleSlime is a negative variant id. The hop and the two-frame cycle live on BlueSlime.
			AIType = NPCID.BlueSlime;
			AnimationType = NPCID.BlueSlime;
			NPC.alpha = 0;
			NPC.color = default;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
			NPC.damage = (int)(NPC.damage * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.LumenSlime.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousGel>(), 1, 1, 2));
		}

		public override Color? GetAlpha(Color drawColor) => Color.White;

		public override void PostAI() {
			NPC.alpha = 0;
			if (!Main.dedServ)
				Lighting.AddLight(NPC.Center, 0.18f, 0.55f, 0.65f);
		}
	}
}
