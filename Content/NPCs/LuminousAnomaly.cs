using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Primordium.Common.Systems;
using Primordium.Common.Utilities;
using Primordium.Content.Biomes;
using Primordium.Content.Items.Accessories;
using Primordium.Content.Items.Consumables;
using Primordium.Content.Items.Materials;
using Primordium.Content.Items.Placeable;
using Primordium.Content.Items.Weapons;
using Primordium.Content.Projectiles;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ReLogic.Utilities;

namespace Primordium.Content.NPCs
{
	/// <summary>
	/// Boss of the Luminous Caverns. It flies through stone, frays out of sight,
	/// throws bolts of cyan energy, cuts a slow beam across the cavern, and tears a jagged line from one raised hand. Tuned for a pre-Plantera hardmode fight.
	/// </summary>
	[AutoloadBossHead]
	public class LuminousAnomaly : ModNPC
	{
		private const int PhaseManifest = 0;
		private const int PhaseFadeOut = 1;
		private const int PhaseGone = 2;
		private const int PhaseFadeIn = 3;
		private const int PhaseLaser = 4;

		private const int LaserInterval = 600;
		private const int LaserWindupTicks = 120;

		private const int FadeOutTicks = 18;
		private const int GoneTicks = 12;
		private const int FadeInTicks = 18;
		private const int WalkFrameCount = 4;
		private const float BodyScale = 2.1f;
		private const int TearInterval = 540;
		private const int ArmRaiseTicks = 120;
		private const int ArmHoldTicks = 120;
		private const int ArmLowerTicks = 90;
		private const int PoseFrameWidth = 202;
		private const int RaiseStageCount = 12;
		private const int PoseFrameHeight = 123;

		// Classic numbers. Expert and Master scale life through balance, and the bolt uses the same ratio as contact damage.
		private const int ClassicContactDamage = 48;
		private const int ClassicBoltDamage = 25;
		private const int ClassicLaserDamage = 30;
		private const int ClassicTearDamage = 50;


		private int contactDamage = -1;
		private int activeLaserWindup = LaserWindupTicks;
		private int activeBeamHold = LuminousAnomalyLaser.HoldTicks;
		private Vector2 reformDestination;
		private bool reformDestinationReady;
		private float laserAim;
		private float laserSign;
		private bool laserLocked;
		private bool laserQueued;
		private float hoverPhase;
		private int tearCycle = -1;
		private int armPose;
		private int armPoseTimer;
		private SlotId beamLoopSlot = SlotId.Invalid;
		private static Asset<Texture2D> raiseSheet;

		private static readonly SoundStyle BeamAttackLoop = SoundID.Item93 with {
			IsLooped = true,
			Volume = 0.5f,
			Pitch = -0.05f,
			MaxInstances = 1
		};

		public bool ChannelingBeam => (int)NPC.ai[0] == PhaseLaser;

		public override void Unload() {
			raiseSheet = null;
		}

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;
			NPCID.Sets.BossBestiaryPriority.Add(Type);

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			NPC.width = 40;
			NPC.height = 88;
			NPC.damage = ClassicContactDamage;
			NPC.defense = 22;
			NPC.lifeMax = 20000;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.value = Item.buyPrice(gold: 2);
			NPC.knockBackResist = 0f;
			NPC.aiStyle = -1;
			NPC.scale = BodyScale;
			NPC.noGravity = true;
			NPC.noTileCollide = true;
			NPC.lavaImmune = true;
			NPC.boss = true;
			Music = MusicID.QueenSlime;
			SpawnModBiomes = new[] { ModContent.GetInstance<LuminousCavernsBiome>().Type };
		}

		public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
			NPC.lifeMax = (int)(NPC.lifeMax * balance);
		}

		public override void OnSpawn(IEntitySource source) {
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			NetworkText text = NetworkText.FromKey("Mods.Primordium.NPCs.LuminousAnomaly.Arrive");
			Color color = new Color(140, 230, 255);
			if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(text.ToString(), color);
			else
				ChatHelper.BroadcastChatMessage(text, color);
		}

		public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.LuminousAnomaly.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) => 0f;

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<LuminousAnomalyBag>()));
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminousAnomalyTrophy>(), 10));

			LeadingConditionRule classic = new LeadingConditionRule(new Conditions.NotExpert());
			classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<LumenShard>(), 1, 8, 14));
			classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<AnomalousFragment>(), 1, 16, 27));
			classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<AnomalysEdge>(), 3));
			classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<Fracturecaster>(), 3));
			classic.OnSuccess(ItemDropRule.Common(ModContent.ItemType<RiftConduit>(), 3));
			classic.OnSuccess(new CommonDrop(ModContent.ItemType<AnomalousHeart>(), 100, 1, 1, 15));
			npcLoot.Add(classic);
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

			if (armPose == 0 || !DrawRaisedArm(spriteBatch, screenPos, drawColor, jitter)) {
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
			}

			DrawBeamWindup(spriteBatch, screenPos);
			if (armPose != 0)
				DrawTearOrb(spriteBatch, jitter);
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
			NPC.noTileCollide = true;
			NPC.spriteDirection = NPC.direction;

			NPC.TargetClosest(false);
			Player player = Main.player[NPC.target];
			if (!player.active || player.dead) {
				if (!TryFindLivingPlayer(out player)) {
					StopBeamAttackSound();
					NPC.velocity.Y -= 0.2f;
					NPC.EncourageDespawn(10);
					return;
				}
			}

			if (NPC.timeLeft < 600)
				NPC.timeLeft = 600;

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
				case PhaseLaser:
					AdvanceLaser(player);
					break;
				default:
					AdvanceManifest(player);
					break;
			}

			if (Main.dedServ)
				return;

			float unstable = Unstable;
			int phase = (int)NPC.ai[0];
			Lighting.AddLight(NPC.Center, 0.08f + unstable * 0.22f, 0.03f + unstable * 0.05f, 0.16f + unstable * 0.2f);
			if (armPose != 0) {
				float raise = ArmRaiseAmount();
				Lighting.AddLight(HandWorld(), raise * 0.45f, raise * 0.1f, raise * 0.6f);
			}
			if (phase == PhaseManifest && NPC.ai[1] % 10f == 0f)
				SpawnMotes(1 + (int)(unstable * 3f));
			else if (phase == PhaseFadeOut || phase == PhaseFadeIn)
				SpawnMotes(3 + (int)(unstable * 4f));
			else if (phase == PhaseLaser) {
				UpdateBeamAttackSound();
				if (NPC.ai[1] < activeLaserWindup) {
					float build = NPC.ai[1] / System.Math.Max(1, activeLaserWindup);
					Lighting.AddLight(HeadPosition(), 0.12f + build * 0.3f, 0.4f + build * 0.5f, 0.55f + build * 0.45f);
					if (NPC.ai[1] % 4f == 0f)
						SpawnBeamWindupDust(build);
				}
				else {
					Lighting.AddLight(HeadPosition(), 0.2f, 0.7f, 0.9f);
				}
			}
			else {
				StopBeamAttackSound();
			}
		}

		public override void OnKill() {
			StopBeamAttackSound();
			LuminousAnomalySystem.MarkDefeated();
		}

		private bool TryFindLivingPlayer(out Player player) {
			int best = -1;
			float bestDistance = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player candidate = Main.player[i];
				if (!candidate.active || candidate.dead)
					continue;

				float distance = Vector2.DistanceSquared(NPC.Center, candidate.Center);
				if (distance >= bestDistance)
					continue;

				bestDistance = distance;
				best = i;
			}

			if (best < 0) {
				player = null;
				return false;
			}

			NPC.target = best;
			player = Main.player[best];
			return true;
		}

		private void AdvanceManifest(Player player) {
			NPC.alpha = 0;
			NPC.dontTakeDamage = false;
			NPC.damage = contactDamage;

			NPC.ai[2] += 1f;
			if (NPC.ai[2] >= LaserInterval && (int)NPC.ai[2] % LaserInterval == 0)
				laserQueued = true;

			// The raise, the hold, and the lower have to finish. A due laser waits until the arm is down.
			if (laserQueued && armPose == 0) {
				laserQueued = false;
				laserLocked = false;
				activeLaserWindup = LaserTelegraphTicks();
				activeBeamHold = BeamPauseTicks();
				if (Main.netMode != NetmodeID.MultiplayerClient)
					NPC.ai[3] = Main.rand.NextBool() ? 1f : -1f;
				SetPhase(PhaseLaser);
				return;
			}

			if (armPose == 1)
				ApplyHover(player, 0.35f, 0.16f, 0.35f);
			else
				ApplyHover(player, 1f, 0.045f, 1.4f);
			if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] % 60f == 0f)
				NPC.netUpdate = true;

			TryShoot(player);
			AdvanceRealityTear();

			// Teleporting waits out the arm animation instead of cutting it off.
			if (armPose != 0)
				return;

			NPC.ai[1]++;
			if (NPC.ai[1] < BlinkInterval())
				return;

			SetPhase(PhaseFadeOut);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.45f, Pitch = -0.35f + Unstable * 0.5f }, NPC.Center);
		}

		private void TryShoot(Player player) {
			const float FullInterval = 210f * 0.6f;
			float interval = MathHelper.Lerp(FullInterval, FullInterval * 0.5f, Unstable);
			if (Main.expertMode) {
				float hurt = 1f - NPC.life / (float)System.Math.Max(1, NPC.lifeMax);
				float progress = MathHelper.Clamp(hurt / 0.9f, 0f, 1f);
				interval = MathHelper.Lerp(FullInterval, FullInterval / 2.5f, progress);
			}

			NPC.ai[3]++;
			bool charging = NPC.ai[3] > interval - 30f;
			if (!Main.dedServ && charging)
				SpawnChargeDust();

			if (NPC.ai[3] < interval)
				return;

			NPC.ai[3] = 0f;
			if (Main.netMode == NetmodeID.MultiplayerClient || !player.active || player.dead)
				return;

			Vector2 muzzle = HeadPosition();
			Vector2 aim = player.Center - muzzle;
			if (aim.LengthSquared() < 16f || aim.Length() > 820f)
				return;

			float spread = MathHelper.Lerp(0.18f, 0.04f, Unstable);
			Vector2 velocity = Vector2.Normalize(aim.RotatedBy(Main.rand.NextFloat(-spread, spread))) * (7.6f * 0.9f);
			muzzle += Vector2.Normalize(velocity) * 12f;
			int damage = System.Math.Max(1, NPC.damage * ClassicBoltDamage / ClassicContactDamage);
			CombatUtilities.SpawnServerProjectile(NPC.GetSource_FromAI(), muzzle, velocity, ModContent.ProjectileType<LuminousAnomalyBolt>(), damage, 2f);
		}

		private void UpdateBeamAttackSound() {
			Vector2 head = HeadPosition();
			if (beamLoopSlot == SlotId.Invalid || !SoundEngine.TryGetActiveSound(beamLoopSlot, out ActiveSound sound) || !sound.IsPlaying)
				beamLoopSlot = SoundEngine.PlaySound(BeamAttackLoop, head);
			else
				sound.Position = head;
		}

		private void StopBeamAttackSound() {
			if (beamLoopSlot == SlotId.Invalid)
				return;

			if (SoundEngine.TryGetActiveSound(beamLoopSlot, out ActiveSound sound))
				sound.Stop();
			beamLoopSlot = SlotId.Invalid;
		}

		private void ApplyHover(Player player, float speedScale, float steer, float slack) {
			float angle = (NPC.ai[2] + hoverPhase) * 0.025f;
			float speed = MathHelper.Lerp(3.4f, 6.2f, Unstable);
			float distance = Vector2.Distance(player.Center, NPC.Center);
			Vector2 hover = player.Center;
			if (distance < 460f) {
				float radiusX = MathHelper.Lerp(150f, 240f, Unstable);
				float radiusY = MathHelper.Lerp(70f, 150f, Unstable);
				hover += new Vector2((float)System.Math.Cos(angle) * radiusX, -20f + (float)System.Math.Sin(angle * 0.8f) * radiusY);
				speed = MathHelper.Lerp(2.6f, 4.8f, Unstable);
			}

			speed *= EnrageSpeedMultiplier * speedScale;
			Vector2 toHover = hover - NPC.Center;
			Vector2 desired = toHover.LengthSquared() < 144f ? Vector2.Zero : Vector2.Normalize(toHover) * speed;
			NPC.velocity = Vector2.Lerp(NPC.velocity, desired, steer);
			if (NPC.velocity.LengthSquared() > (speed + slack) * (speed + slack))
				NPC.velocity = Vector2.Normalize(NPC.velocity) * (speed + slack);
			if (System.Math.Abs(NPC.velocity.X) > 0.15f)
				NPC.direction = NPC.velocity.X > 0f ? 1 : -1;
		}

		private void AdvanceLaser(Player player) {
			NPC.alpha = 0;
			NPC.dontTakeDamage = false;
			NPC.damage = contactDamage;
			hoverPhase += 1f;
			ApplyHover(player, 0.5f, 0.045f, 1.4f);
			NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;
			NPC.spriteDirection = NPC.direction;

			if (!laserLocked) {
				Vector2 toPlayer = player.Center - HeadPosition();
				if (toPlayer.LengthSquared() < 1f)
					toPlayer = new Vector2(NPC.direction, -0.15f);
				laserAim = toPlayer.ToRotation();
				laserSign = NPC.ai[3] < 0f ? -1f : 1f;
				laserLocked = true;
			}

			NPC.ai[1]++;
			float startAngle = laserAim - laserSign * (LuminousAnomalyLaser.Arc * 0.5f);
			if ((int)NPC.ai[1] == activeLaserWindup && Main.netMode != NetmodeID.MultiplayerClient) {
				int damage = System.Math.Max(1, NPC.damage * ClassicLaserDamage / ClassicContactDamage);
				CombatUtilities.SpawnServerProjectile(
					NPC.GetSource_FromAI(),
					HeadPosition(),
					Vector2.Zero,
					ModContent.ProjectileType<LuminousAnomalyLaser>(),
					damage,
					0f,
					NPC.whoAmI,
					laserSign * (activeBeamHold + 1),
					startAngle);
			}

			if (NPC.ai[1] >= activeLaserWindup + activeBeamHold + LuminousAnomalyLaser.SweepTicks + 2) {
				NPC.ai[3] = 0f;
				laserLocked = false;
				SetPhase(PhaseManifest);
			}
		}

		// Head centroid on the unflipped sheet, measured from the feet where PreDraw anchors the sprite.
		public Vector2 HeadPosition() {
			Vector2 offset = new Vector2(-1.5f, -95f) * NPC.scale;
			if (NPC.spriteDirection > 0)
				offset.X = -offset.X;

			return NPC.Bottom + new Vector2(0f, NPC.gfxOffY) + offset;
		}

		private void DrawBeamWindup(SpriteBatch spriteBatch, Vector2 screenPos) {
			if ((int)NPC.ai[0] != PhaseLaser || NPC.ai[1] >= activeLaserWindup || Main.dedServ)
				return;

			float build = NPC.ai[1] / System.Math.Max(1, activeLaserWindup);
			Vector2 head = HeadPosition() - screenPos;
			const int lineCount = 12;
			float orbit = MathHelper.Lerp(132f, 44f, build);
			Color lineColor = Color.White * (0.3f + build * 0.55f);

			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			for (int i = 0; i < lineCount; i++) {
				float angle = i * MathHelper.TwoPi / lineCount + NPC.ai[1] * 0.05f;
				Vector2 outer = head + angle.ToRotationVector2() * orbit;
				Vector2 inner = Vector2.Lerp(outer, head, MathHelper.Clamp(build * 1.08f, 0f, 0.96f));
				DrawWindupLine(spriteBatch, outer, inner, lineColor, MathHelper.Lerp(1f, 1.6f, build));
			}

			float core = MathHelper.Lerp(5f, 26f, build) * (NPC.scale / BodyScale);
			LuminousAnomalyLaser.DrawEllipse(head, core * 1.1f, core * 1.1f, Color.White * (0.18f + build * 0.22f));
			LuminousAnomalyLaser.DrawEllipse(head, core * 0.5f, core * 0.5f, Color.White * (0.35f + build * 0.45f));
			LuminousAnomalyLaser.DrawEllipse(head, core * 0.225f, core * 0.225f, Color.White * (0.55f + build * 0.4f));
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		private static void DrawWindupLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness) {
			Vector2 edge = end - start;
			float length = edge.Length();
			if (length < 2f)
				return;

			Texture2D pixel = TextureAssets.MagicPixel.Value;
			spriteBatch.Draw(pixel, start, new Rectangle(0, 0, 1, 1), color, edge.ToRotation(), Vector2.Zero, new Vector2(length, thickness), SpriteEffects.None, 0f);
		}

		private void SpawnBeamWindupDust(float build) {
			Vector2 head = HeadPosition();
			float orbit = MathHelper.Lerp(124f, 22f, build);
			float angle = Main.rand.NextFloat(MathHelper.TwoPi);
			Vector2 spawn = head + angle.ToRotationVector2() * orbit;
			Vector2 toHead = head - spawn;
			if (toHead.LengthSquared() < 1f)
				return;

			Dust streak = Dust.NewDustDirect(spawn, 0, 0, DustID.IceTorch, newColor: Color.White);
			streak.noGravity = true;
			streak.velocity = Vector2.Normalize(toHead) * MathHelper.Lerp(2.4f, 7.5f, build);
			streak.scale = MathHelper.Lerp(0.65f, 1.15f, build);
			streak.fadeIn = 0.2f;

			if (Main.rand.NextBool(3)) {
				Dust bloom = Dust.NewDustDirect(head, 0, 0, DustID.IceTorch, newColor: Color.White);
				bloom.noGravity = true;
				bloom.velocity = Main.rand.NextVector2Circular(0.35f, 0.35f);
				bloom.scale = MathHelper.Lerp(0.55f, 1.9f, build);
				bloom.alpha = (int)MathHelper.Lerp(220, 60, build);
			}
		}

		private void SpawnChargeDust() {
			Vector2 head = HeadPosition();
			Color charge = new Color(72, 220, 255);
			Dust mote = Dust.NewDustDirect(head, 0, 0, DustID.IceTorch, newColor: charge);
			mote.noGravity = true;
			mote.velocity = Main.rand.NextVector2Circular(1.6f, 1.6f);
			mote.scale = 1.35f;
			mote.position = head + Main.rand.NextVector2Circular(10f, 8f);
			mote.color = Color.Lerp(charge, new Color(180, 255, 255), Main.rand.NextFloat(0.25f, 0.55f));
		}

		private void AdvanceFadeOut() {
			NPC.ai[1]++;
			NPC.alpha = (int)MathHelper.Clamp(NPC.ai[1] / FadeOutTicks * 255f, 0f, 255f);
			NPC.velocity *= 0.82f;
			NPC.damage = NPC.ai[1] > 8f ? 0 : contactDamage;
			if (NPC.ai[1] == 1f && Main.netMode != NetmodeID.MultiplayerClient)
				MarkReformDestination();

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
				if (!reformDestinationReady)
					MarkReformDestination();

				NPC.position = reformDestination;
				reformDestinationReady = false;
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

		private void MarkReformDestination() {
			reformDestination = FindReformPosition();
			reformDestinationReady = true;
			CombatUtilities.SpawnServerProjectile(
				NPC.GetSource_FromAI(),
				reformDestination + NPC.Size / 2f,
				Vector2.Zero,
				ModContent.ProjectileType<LuminousAnomalyBlinkFlash>(),
				0,
				0f);
		}

		private Vector2 FindReformPosition() {
			Player player = Main.player[NPC.target];
			Vector2 origin = player.active && !player.dead ? player.Center : NPC.Center;
			float reach = MathHelper.Lerp(140f, 280f, Unstable);
			for (int attempt = 0; attempt < 16; attempt++) {
				float angle = Unstable > 0.45f && Main.rand.NextBool()
					? Main.rand.NextFloat(MathHelper.TwoPi)
					: Main.rand.NextFloat(-1.2f, 1.2f) - MathHelper.PiOver2;
				Vector2 spot = origin + angle.ToRotationVector2() * (reach * Main.rand.NextFloat(0.65f, 1f));
				spot.X = Utils.Clamp(spot.X, 320f, Main.maxTilesX * 16f - 320f);
				spot.Y = Utils.Clamp(spot.Y, 320f, Main.maxTilesY * 16f - 320f);
				if (Vector2.Distance(spot, origin) > 96f)
					return spot - new Vector2(NPC.width, NPC.height) / 2f;
			}

			return NPC.position;
		}

		private void SetPhase(int phase) {
			if (phase != PhaseManifest)
				armPose = 0;

			NPC.ai[0] = phase;
			NPC.ai[1] = 0f;
			if (Main.netMode != NetmodeID.MultiplayerClient)
				NPC.netUpdate = true;
		}

		private float BlinkInterval() {
			float blinkInterval = MathHelper.Lerp(260f, 80f, Unstable) * 1.25f;
			if (NPC.life * 2 < NPC.lifeMax)
				blinkInterval *= 0.5f;

			return blinkInterval;
		}

		private void AdvanceRealityTear() {
			int cycle = (int)NPC.ai[2] / TearInterval;
			if (tearCycle < 0) {
				tearCycle = cycle;
			}
			else if (cycle != tearCycle) {
				tearCycle = cycle;
				if (armPose == 0 && NPC.ai[1] + 1f < BlinkInterval() && !TearAlreadyActive()) {
					armPose = 1;
					armPoseTimer = 0;
				}
			}

			if (armPose == 0)
				return;

			armPoseTimer++;
			if (armPose == 1 && armPoseTimer >= ArmRaiseTicks) {
				SpawnRealityTear();
				armPose = 2;
				armPoseTimer = 0;
				if (!Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.55f, Pitch = 0.35f }, HandWorld());
			}
			else if (armPose == 2 && armPoseTimer >= ArmHoldTicks) {
				armPose = 3;
				armPoseTimer = 0;
			}
			else if (armPose == 3 && armPoseTimer >= ArmLowerTicks) {
				armPose = 0;
			}
		}

		private void SpawnRealityTear() {
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			int damage = System.Math.Max(1, NPC.damage * ClassicTearDamage / ClassicContactDamage);
			CombatUtilities.SpawnServerProjectile(
				NPC.GetSource_FromAI(),
				HandWorld(),
				Vector2.Zero,
				ModContent.ProjectileType<LuminousAnomalyRealityTear>(),
				damage,
				0f,
				NPC.whoAmI,
				Main.rand.Next(1, 100000));
		}

		private bool TearAlreadyActive() {
			int type = ModContent.ProjectileType<LuminousAnomalyRealityTear>();
			for (int i = 0; i < Main.maxProjectiles; i++) {
				Projectile projectile = Main.projectile[i];
				if (projectile.active && projectile.type == type && (int)projectile.ai[0] == NPC.whoAmI)
					return true;
			}

			return false;
		}

		private float ArmRaiseAmount() {
			float amount = 0f;
			if (armPose == 1)
				amount = armPoseTimer / (float)ArmRaiseTicks;
			else if (armPose == 2)
				amount = 1f;
			else if (armPose == 3)
				amount = 1f - armPoseTimer / (float)ArmLowerTicks;

			amount = MathHelper.Clamp(amount, 0f, 1f);
			return amount * amount * (3f - 2f * amount);
		}

		private static readonly Vector2[] RaiseHands = {
			new(132.5f, 89f),
			new(139.8f, 86.5f),
			new(146.4f, 82.5f),
			new(151.9f, 77f),
			new(156f, 70.5f),
			new(158.5f, 63.2f),
			new(159.2f, 55.5f),
			new(158.2f, 47.9f),
			new(155.5f, 40.6f),
			new(151.2f, 34.2f),
			new(145.6f, 28.9f),
			new(138.9f, 25.1f)
		};

		private int RaiseStage() => (int)MathHelper.Clamp((float)System.Math.Round(ArmRaiseAmount() * (RaiseStageCount - 1)), 0f, RaiseStageCount - 1);

		private Vector2 HandWorld() {
			Vector2 hand = RaiseHands[RaiseStage()];
			Vector2 offset = hand - new Vector2(PoseFrameWidth / 2f, PoseFrameHeight - 2f);
			if (NPC.spriteDirection > 0)
				offset.X = -offset.X;

			return NPC.Bottom + new Vector2(0f, NPC.gfxOffY) + offset * NPC.scale;
		}

		private bool DrawRaisedArm(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor, Vector2 jitter) {
			raiseSheet ??= ModContent.Request<Texture2D>("Primordium/Content/NPCs/LuminousAnomalyRaise");
			if (!raiseSheet.IsLoaded)
				return false;

			Texture2D texture = raiseSheet.Value;
			int walk = NPC.frame.Y / PoseFrameHeight;
			if (walk < 0 || walk > 3)
				walk = 0;

			int stage = RaiseStage();
			Rectangle source = new Rectangle(0, (stage * WalkFrameCount + walk) * PoseFrameHeight, PoseFrameWidth, PoseFrameHeight);
			if (source.Bottom > texture.Height)
				return false;

			Vector2 bottom = NPC.Bottom - screenPos + new Vector2(0f, NPC.gfxOffY) + jitter;
			Vector2 origin = new Vector2(PoseFrameWidth / 2f, PoseFrameHeight - 2f);
			SpriteEffects effects = NPC.spriteDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			spriteBatch.Draw(texture, bottom, source, NPC.GetAlpha(drawColor), 0f, origin, NPC.scale, effects, 0f);
			return true;
		}

		private void DrawTearOrb(SpriteBatch spriteBatch, Vector2 jitter) {
			float raise = ArmRaiseAmount();
			if (raise <= 0.02f)
				return;

			Vector2 hand = HandWorld() - Main.screenPosition + jitter;
			float pulse = 0.85f + 0.15f * (float)System.Math.Sin(Main.GameUpdateCount * 0.35f);
			float radius = 8f * NPC.scale * pulse;
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			LuminousAnomalyLaser.DrawEllipse(hand, radius, radius, new Color(150, 60, 255) * (raise * 0.55f));
			LuminousAnomalyLaser.DrawEllipse(hand, radius * 0.48f, radius * 0.48f, new Color(230, 180, 255) * raise);
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		private float LifeRatio => NPC.life / (float)System.Math.Max(1, NPC.lifeMax);

		private float Unstable => MathHelper.Clamp(1f - LifeRatio, 0f, 1f);

		private int LaserTelegraphTicks() {
			float life = LifeRatio;
			float ticks;
			if (life >= 0.9f)
				ticks = 90f;
			else if (life >= 0.7f)
				ticks = MathHelper.Lerp(60f, 90f, (life - 0.7f) / 0.2f);
			else if (life >= 0.4f)
				ticks = MathHelper.Lerp(30f, 60f, (life - 0.4f) / 0.3f);
			else
				ticks = 30f;

			return System.Math.Max(1, (int)System.Math.Round(ticks));
		}

		private int BeamPauseTicks() {
			int steps = (int)System.Math.Floor((1f - LifeRatio) * 10f + 0.001f);
			float factor = System.Math.Max(0f, 1f - 0.15f * steps);
			return (int)System.Math.Round(LuminousAnomalyLaser.HoldTicks * factor);
		}

		private float EnrageSpeedMultiplier {
			get {
				float bonus = 0f;
				if (LifeRatio <= 0.75f)
					bonus = 0.20f;
				if (LifeRatio <= 0.5f)
					bonus = 0.40f;
				if (LifeRatio <= 0.25f)
					bonus = 0.60f;
				if (bonus > 0f && Main.expertMode)
					bonus += 0.15f;

				return 1f + bonus;
			}
		}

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
