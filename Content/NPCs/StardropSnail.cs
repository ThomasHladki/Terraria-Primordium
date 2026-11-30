using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Primordium.Content.Biomes;
using Primordium.Content.Dusts;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.NPCs
{
	public class StardropSnail : ModNPC
	{
		private const float SpawnWeight = 0.05f;
		private const float CrawlSpeed = 0.35f;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 6;
			Main.npcCatchable[Type] = true;
			NPCID.Sets.CountsAsCritter[Type] = true;
			NPCID.Sets.TakesDamageFromHostilesWithoutBeingFriendly[Type] = true;
		}

		public override void SetDefaults() {
			NPC.CloneDefaults(NPCID.GlowingSnail);
			NPC.catchItem = ModContent.ItemType<Items.StardropSnail>();
			AIType = NPCID.GlowingSnail;
			NPC.width = 22;
			NPC.height = 14;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.StardropSnail.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void FindFrame(int frameHeight) {
			if (System.Math.Abs(NPC.velocity.X) < 0.05f) {
				NPC.frame.Y = 0;
				return;
			}

			NPC.frameCounter++;
			if (NPC.frameCounter < 14)
				return;

			NPC.frameCounter = 0;
			NPC.frame.Y += frameHeight;
			if (NPC.frame.Y >= frameHeight * Main.npcFrameCount[Type])
				NPC.frame.Y = 0;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			Texture2D texture = TextureAssets.Npc[Type].Value;
			// Same pivot and flip as the vanilla snail, so the head leads and wall climbs stay against the blocks.
			// The sheet faces left. spriteDirection 1 is the flipped, right-facing pose.
			Vector2 origin = NPC.frame.Size() / 2f;
			SpriteEffects effects = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			// The belly is closer to the middle of the frame than the hitbox edge, so a vertical climb leaves a gap.
			Vector2 towardSurface = new Vector2(0f, 1f).RotatedBy(NPC.rotation);
			float wallGap = NPC.width / 2f - 8f;
			Vector2 pos = NPC.Center - screenPos + new Vector2(towardSurface.X * wallGap, 0f);
			spriteBatch.Draw(texture, pos, NPC.frame, NPC.GetAlpha(drawColor), NPC.rotation, origin, NPC.scale, effects, 0f);
			return false;
		}

		public override Color? GetAlpha(Color drawColor) => Color.White;

		public override void PostAI() {
			if (System.Math.Abs(NPC.rotation) < 0.2f && System.Math.Abs(NPC.velocity.X) > CrawlSpeed)
				NPC.velocity.X = System.Math.Sign(NPC.velocity.X) * CrawlSpeed;

			if (Main.dedServ)
				return;

			Lighting.AddLight(NPC.Center, 0.04f, 0.1f, 0.13f);
			if (System.Math.Abs(NPC.velocity.X) < 0.05f || Main.GameUpdateCount % 12 != 0)
				return;

			Color color = Main.rand.NextBool() ? new Color(150, 220, 250) : new Color(176, 150, 230);
			Vector2 pos = NPC.Bottom + new Vector2(-NPC.direction * 4f, -3f);
			Dust mote = Dust.NewDustPerfect(pos, ModContent.DustType<LumenMote>(), Vector2.Zero, 110, color, 0.4f);
			mote.noLight = true;
			mote.customData = new LumenMote.State { Drift = new Vector2(-NPC.direction * 0.04f, -0.06f) };
		}
	}
}
