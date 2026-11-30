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
	public class Gloomstalker : ModNPC
	{
		private const int StateApproach = 0;
		private const int StateTelegraph = 1;
		private const int StateLeap = 2;
		private const int StateRecover = 3;

		private const float ApproachSpeed = 0.9f;
		private const float LeapSpeedX = 7.4f;
		private const float LeapSpeedY = -6.4f;
		private const int TelegraphTicks = 48;
		private const int RecoverTicks = 56;
		private const int ApproachTicks = 40;
		private const int LeapTimeout = 70;
		private const float SpawnWeight = 0.07f;
		private const float BodyScale = 0.75f;

		public override void SetStaticDefaults() {
			// Walk 0-3, crouch 4, pounce push 5, pounce stretch 6.
			Main.npcFrameCount[Type] = 7;

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			NPC.width = 42;
			NPC.height = 20;
			NPC.scale = BodyScale;
			NPC.damage = 28;
			NPC.defense = 8;
			NPC.lifeMax = 135;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath1;
			NPC.value = 200f;
			NPC.knockBackResist = 0.35f;
			NPC.aiStyle = -1;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
		}

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.Gloomstalker.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (Main.hardMode || spawnInfo.Water || spawnInfo.Invasion || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousGel>(), 1, 1, 2));
		}

		public override void FindFrame(int frameHeight) {
			int state = (int)NPC.ai[0];
			if (state == StateTelegraph) {
				NPC.frame.Y = frameHeight * 4;
				return;
			}

			if (state == StateLeap) {
				NPC.frame.Y = frameHeight * (NPC.ai[1] < 10f ? 5 : 6);
				return;
			}

			if (state == StateRecover || System.Math.Abs(NPC.velocity.X) < 0.2f) {
				NPC.frame.Y = 0;
				return;
			}

			NPC.frameCounter++;
			if (NPC.frameCounter < 7)
				return;

			NPC.frameCounter = 0;
			NPC.frame.Y += frameHeight;
			if (NPC.frame.Y >= frameHeight * 4)
				NPC.frame.Y = 0;
		}

		public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			Texture2D texture = TextureAssets.Npc[Type].Value;
			int frameHeight = texture.Height / Main.npcFrameCount[Type];
			Vector2 origin = new Vector2(texture.Width / 2f, frameHeight - 2f);
			SpriteEffects effects = NPC.spriteDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			spriteBatch.Draw(texture, NPC.Bottom - screenPos + new Vector2(0f, NPC.gfxOffY), NPC.frame, NPC.GetAlpha(drawColor), NPC.rotation, origin, BodyScale, effects, 0f);
			return false;
		}

		public override Color? GetAlpha(Color drawColor) {
			float charge = MarkingCharge();
			if (charge <= 0f)
				return null;

			return Color.Lerp(drawColor, Color.White, charge);
		}

		public override void AI() {
			NPC.spriteDirection = NPC.direction;

			if ((int)NPC.ai[0] != StateLeap)
				Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

			if (NPC.velocity.Y < 10f)
				NPC.velocity.Y += 0.28f;

			switch ((int)NPC.ai[0]) {
				case StateTelegraph:
					TickTelegraph();
					break;
				case StateLeap:
					TickLeap();
					break;
				case StateRecover:
					TickRecover();
					break;
				default:
					TickApproach();
					break;
			}

			if (Main.dedServ)
				return;

			float charge = MarkingCharge();
			Lighting.AddLight(NPC.Center, 0.04f + charge * 0.28f, 0.12f + charge * 0.62f, 0.15f + charge * 0.7f);
			if (charge <= 0.2f || Main.GameUpdateCount % 6 != 0)
				return;

			Dust spark = Dust.NewDustDirect(NPC.Top, NPC.width, 4, DustID.IceTorch);
			spark.noGravity = true;
			spark.velocity *= 0.2f;
			spark.scale = 0.9f;
		}

		private void TickApproach() {
			NPC.TargetClosest(faceTarget: false);
			Player player = Main.player[NPC.target];
			bool hunting = player.active && !player.dead && NPC.Distance(player.Center) < 720f;
			if (hunting)
				NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;
			else if (NPC.collideX)
				NPC.direction *= -1;

			NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, NPC.direction * ApproachSpeed, 0.08f);
			if (NPC.collideX && Grounded() && NPC.velocity.Y >= 0f)
				NPC.velocity.Y = -4.2f;

			NPC.ai[1] += 1f;
			if (!hunting || NPC.ai[1] < ApproachTicks || !Grounded() || !CanLeap(player))
				return;

			SetState(StateTelegraph);
		}

		private void TickTelegraph() {
			NPC.TargetClosest(faceTarget: false);
			Player player = Main.player[NPC.target];
			NPC.velocity.X *= 0.7f;
			if (player.active && !player.dead)
				NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;

			bool starting = NPC.ai[1] == 0f;
			NPC.ai[1] += 1f;
			if (starting && !Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.55f, Pitch = -0.4f }, NPC.Center);

			if (NPC.ai[1] < TelegraphTicks)
				return;

			if (!player.active || player.dead) {
				SetState(StateApproach);
				return;
			}

			float dir = player.Center.X >= NPC.Center.X ? 1f : -1f;
			NPC.direction = (int)dir;
			NPC.velocity.X = dir * LeapSpeedX;
			NPC.velocity.Y = player.Center.Y < NPC.Center.Y - 48f ? -8f : LeapSpeedY;
			SetState(StateLeap);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item17, NPC.Center);
		}

		private void TickLeap() {
			NPC.ai[1] += 1f;
			if ((Grounded() && NPC.ai[1] > 8f) || NPC.ai[1] > LeapTimeout || (NPC.collideX && NPC.ai[1] > 6f))
				SetState(StateRecover);
		}

		private void TickRecover() {
			NPC.velocity.X *= 0.85f;
			NPC.ai[1] += 1f;
			if (NPC.ai[1] >= RecoverTicks)
				SetState(StateApproach);
		}

		private void SetState(int state) {
			NPC.ai[0] = state;
			NPC.ai[1] = 0f;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				NPC.netUpdate = true;
		}

		private bool Grounded() => NPC.collideY && NPC.velocity.Y >= 0f;

		private bool CanLeap(Player player) {
			float dx = System.Math.Abs(player.Center.X - NPC.Center.X);
			float dy = player.Center.Y - NPC.Center.Y;
			return dx > 48f && dx < 220f && dy > -140f && dy < 90f
				&& Collision.CanHitLine(NPC.Center, 1, 1, player.Center, 1, 1);
		}

		private float MarkingCharge() {
			int state = (int)NPC.ai[0];
			if (state == StateLeap)
				return 1f;

			if (state != StateTelegraph)
				return 0f;

			return MathHelper.Clamp(NPC.ai[1] / TelegraphTicks, 0f, 1f);
		}
	}
}
