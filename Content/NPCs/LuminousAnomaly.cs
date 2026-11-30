using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Primordium.Content.Biomes;
using Primordium.Content.Items.Materials;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.NPCs
{
	/// <summary>
	/// Rare hardmode humanoid from the far side of the dormant rift. Its pieces never finish joining,
	/// and it slips out of place more often as it is hurt.
	/// </summary>
	public class LuminousAnomaly : ModNPC
	{
		private const int PhaseManifest = 0;
		private const int PhaseFadeOut = 1;
		private const int PhaseGone = 2;
		private const int PhaseFadeIn = 3;

		private const int FadeOutTicks = 24;
		private const int GoneTicks = 12;
		private const int FadeInTicks = 18;
		private const int WalkFrameCount = 4;
		private const float SpawnWeight = 0.04f;
		private const float BodyScale = 1.55f;


		private int contactDamage = -1;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 4;

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			NPC.width = 40;
			NPC.height = 88;
			NPC.damage = 48;
			NPC.defense = 16;
			NPC.lifeMax = 200;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.value = 800f;
			NPC.knockBackResist = 0.45f;
			NPC.aiStyle = -1;
            NPC.scale = BodyScale;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.LuminousAnomaly.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (!Main.hardMode || spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LumenShard>(), 1, 1, 3));
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousGel>(), 2, 1, 2));
		}

		public override void FindFrame(int frameHeight) {
			int ticks = (int)NPC.ai[0] == PhaseManifest ? 12 : 7;
			NPC.frameCounter++;
			if (NPC.frameCounter < ticks)
				return;

			NPC.frameCounter = 0;
			NPC.frame.Y += frameHeight;
			if (NPC.frame.Y >= frameHeight * WalkFrameCount)
				NPC.frame.Y = 0;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			Texture2D texture = TextureAssets.Npc[Type].Value;
			int frameHeight = texture.Height / Main.npcFrameCount[Type];
			Vector2 origin = new Vector2(texture.Width / 2f, frameHeight - 2f);
			SpriteEffects effects = NPC.spriteDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			float unstable = Unstable;
			Vector2 jitter = Vector2.Zero;
			if (unstable > 0.2f || (int)NPC.ai[0] != PhaseManifest)
				jitter = Main.rand.NextVector2Circular(unstable * 4f + ((int)NPC.ai[0] == PhaseManifest ? 0f : 2f), unstable * 3f);

			spriteBatch.Draw(
				texture,
				NPC.Bottom - screenPos + new Vector2(0f, NPC.gfxOffY) + jitter,
				NPC.frame,
				NPC.GetAlpha(drawColor),
				NPC.rotation,
				origin,
				NPC.scale,
				effects,
				0f);
			return false;
		}

		public override void HitEffect(NPC.HitInfo hit) {
			if (Main.dedServ)
				return;

			int count = NPC.life <= 0 ? 18 : 6;
			for (int i = 0; i < count; i++) {
				Dust mote = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 2 == 0 ? DustID.Shadowflame : DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity *= 0.6f;
				mote.scale = 1.1f;
			}
		}

		public override void AI() {
			if (contactDamage < 0)
				contactDamage = NPC.damage;

			NPC.noGravity = true;
			NPC.spriteDirection = NPC.direction;

			NPC.TargetClosest(false);
			Player player = Main.player[NPC.target];
			bool engaged = player.active && !player.dead && Vector2.Distance(player.Center, NPC.Center) < 880f;

			switch ((int)NPC.ai[0]) {
				case PhaseFadeOut:
					AdvanceFadeOut();
					break;
				case PhaseGone:
					AdvanceGone();
					break;
				case PhaseFadeIn:
					AdvanceFadeIn();
					break;
				default:
					AdvanceManifest(player, engaged);
					break;
			}

			if (Main.dedServ)
				return;

			float unstable = Unstable;
			int phase = (int)NPC.ai[0];
			Lighting.AddLight(NPC.Center, 0.08f + unstable * 0.22f, 0.03f + unstable * 0.05f, 0.16f + unstable * 0.2f);
			if (phase == PhaseManifest && NPC.ai[1] % 10f == 0f)
				SpawnMotes(1 + (int)(unstable * 3f));
			else if (phase == PhaseFadeOut || phase == PhaseFadeIn)
				SpawnMotes(3 + (int)(unstable * 4f));
		}

		private void AdvanceManifest(Player player, bool engaged) {
			NPC.alpha = 0;
			NPC.dontTakeDamage = false;
			NPC.damage = contactDamage;

			if (!engaged) {
				NPC.velocity *= 0.94f;
				return;
			}

			NPC.ai[2] += 1f;
			float angle = NPC.ai[2] * 0.03f;
			float speed = MathHelper.Lerp(2.1f, 4.2f, Unstable);
			float radiusX = MathHelper.Lerp(100f, 170f, Unstable);
			float radiusY = MathHelper.Lerp(48f, 110f, Unstable);
			Vector2 hover = player.Center + new Vector2((float)System.Math.Cos(angle) * radiusX, -36f + (float)System.Math.Sin(angle * 0.85f) * radiusY);
			Vector2 toHover = hover - NPC.Center;
			Vector2 desired = toHover.LengthSquared() < 144f ? Vector2.Zero : Vector2.Normalize(toHover) * speed;
			NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.05f);
			if (NPC.velocity.LengthSquared() > (speed + 1.2f) * (speed + 1.2f))
				NPC.velocity = Vector2.Normalize(NPC.velocity) * (speed + 1.2f);
			if (System.Math.Abs(NPC.velocity.X) > 0.15f)
				NPC.direction = NPC.velocity.X > 0f ? 1 : -1;
			if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] % 60f == 0f)
				NPC.netUpdate = true;

			NPC.ai[1]++;
			if (NPC.ai[1] < MathHelper.Lerp(260f, 80f, Unstable))
				return;

			SetPhase(PhaseFadeOut);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.45f, Pitch = -0.35f + Unstable * 0.5f }, NPC.Center);
		}

		private void AdvanceFadeOut() {
			NPC.ai[1]++;
			NPC.alpha = (int)MathHelper.Clamp(NPC.ai[1] / FadeOutTicks * 255f, 0f, 255f);
			NPC.velocity *= 0.82f;
			NPC.damage = NPC.ai[1] > 8f ? 0 : contactDamage;
			if (NPC.ai[1] >= FadeOutTicks)
				SetPhase(PhaseGone);
		}

		private void AdvanceGone() {
			NPC.ai[1]++;
			NPC.alpha = 255;
			NPC.dontTakeDamage = true;
			NPC.damage = 0;
			NPC.velocity = Vector2.Zero;

			if (NPC.ai[1] == 1f && Main.netMode != NetmodeID.MultiplayerClient) {
				NPC.position = FindReformPosition();
				NPC.netUpdate = true;
			}

			if (NPC.ai[1] >= GoneTicks)
				SetPhase(PhaseFadeIn);
		}

		private void AdvanceFadeIn() {
			NPC.ai[1]++;
			NPC.alpha = (int)MathHelper.Clamp(255f - NPC.ai[1] / FadeInTicks * 255f, 0f, 255f);
			NPC.dontTakeDamage = false;
			NPC.damage = NPC.ai[1] < 8f ? 0 : contactDamage;

			if (NPC.ai[1] == 1f && !Main.dedServ) {
				SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.4f, Pitch = 0.15f + Unstable * 0.35f }, NPC.Center);
				SpawnMotes(14 + (int)(Unstable * 10f));
			}

			if (NPC.ai[1] < FadeInTicks)
				return;

			NPC.alpha = 0;
			SetPhase(PhaseManifest);
		}

		private Vector2 FindReformPosition() {
			Player player = Main.player[NPC.target];
			Vector2 origin = player.active && !player.dead ? player.Center : NPC.Center;
			float reach = MathHelper.Lerp(96f, 210f, Unstable);
			for (int attempt = 0; attempt < 16; attempt++) {
				float angle = Unstable > 0.45f && Main.rand.NextBool()
					? Main.rand.NextFloat(MathHelper.TwoPi)
					: Main.rand.NextFloat(-1.2f, 1.2f) - MathHelper.PiOver2;
				Vector2 spot = origin + angle.ToRotationVector2() * (reach * Main.rand.NextFloat(0.65f, 1f));
				Vector2 topLeft = spot - new Vector2(NPC.width, NPC.height) / 2f;
				if (Vector2.Distance(spot, origin) > 72f && IsOpen(topLeft))
					return topLeft;
			}

			return NPC.position;
		}

		private bool IsOpen(Vector2 topLeft) {
			int x0 = (int)(topLeft.X / 16f);
			int y0 = (int)(topLeft.Y / 16f);
			int x1 = (int)((topLeft.X + NPC.width) / 16f);
			int y1 = (int)((topLeft.Y + NPC.height) / 16f);
			for (int x = x0; x <= x1; x++) {
				for (int y = y0; y <= y1; y++) {
					if (x < 10 || y < 10 || x >= Main.maxTilesX - 10 || y >= Main.maxTilesY - 10 || WorldGen.SolidTile(x, y))
						return false;
				}
			}

			return true;
		}

		private void SetPhase(int phase) {
			NPC.ai[0] = phase;
			NPC.ai[1] = 0f;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				NPC.netUpdate = true;
		}

		private float Unstable => MathHelper.Clamp(1f - NPC.life / (float)System.Math.Max(1, NPC.lifeMax), 0f, 1f);

		private void SpawnMotes(int count) {
			for (int i = 0; i < count; i++) {
				Dust mote = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 2 == 0 ? DustID.Shadowflame : DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity = Main.rand.NextVector2Circular(1.4f, 1.4f);
				mote.scale = Main.rand.NextFloat(0.8f, 1.3f);
				mote.noLight = false;
			}
		}
	}
}
