using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Content.Biomes;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.NPCs
{
	public class Lumenfly : ModNPC
	{
		private const float SpawnWeight = 0.05f;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 4;
			Main.npcCatchable[Type] = true;
			NPCID.Sets.CountsAsCritter[Type] = true;
			NPCID.Sets.TakesDamageFromHostilesWithoutBeingFriendly[Type] = true;
		}

		public override void SetDefaults() {
			NPC.CloneDefaults(NPCID.Firefly);
			NPC.catchItem = ModContent.ItemType<Items.Lumenfly>();
			AIType = NPCID.Firefly;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.Lumenfly.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void FindFrame(int frameHeight) {
			NPC.frameCounter++;
			if (NPC.frameCounter < 6)
				return;

			NPC.frameCounter = 0;
			NPC.frame.Y += frameHeight;
			if (NPC.frame.Y >= frameHeight * Main.npcFrameCount[Type])
				NPC.frame.Y = 0;
		}

		public override void PostAI() {
			Lighting.AddLight(NPC.Center, 0.22f, 0.5f, 0.65f);
		}

		public override Color? GetAlpha(Color drawColor) => Color.White;
	}
}
