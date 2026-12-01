using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Primordium.Common.Utilities;
using Primordium.Content.Biomes;
using Primordium.Content.Items.Materials;
using Primordium.Content.Projectiles;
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
	/// Rift-born miniboss of the Luminous Caverns. It flies through stone, frays out of sight,
	/// throws bolts of cyan energy, and cuts a slow beam across the cavern. Tuned for a pre-Plantera hardmode fight.
	/// </summary>
	public class LuminousAnomaly : ModNPC
	{
		private const int PhaseManifest = 0;
		private const int PhaseFadeOut = 1;
		private const int PhaseGone = 2;
		private const int PhaseFadeIn = 3;
		private const int PhaseLaser = 4;

		private const int LaserInterval = 600;
		private const int LaserTelegraphTicks = 60;

		private const int FadeOutTicks = 24;
		private const int GoneTicks = 12;
		private const int FadeInTicks = 18;
		private const int WalkFrameCount = 4;
		private const float SpawnWeight = 0.01f;
		private const float BodyScale = 1.85f;

		// Classic numbers. Expert and Master scale life through balance, and the bolt uses the same ratio as contact damage.
		private const int ClassicContactDamage = 54;
		private const int ClassicBoltDamage = 36;
		private const int ClassicLaserDamage = 42;


		private int contactDamage = -1;
		private float laserAim;
		private float laserSign;
		private bool laserLocked;

		public bool ChannelingBeam => (int)NPC.ai[0] == PhaseLaser;

		public override void SetStaticDefaults() {
			Main.npcFrameCount[Type] = 4;
			NPCID.Sets.MPAllowedEnemies[Type] = true;
			NPCID.Sets.ShouldBeCountedAsBoss[Type] = true;

			NPCID.Sets.NPCBestiaryDrawModifiers draw = new NPCID.Sets.NPCBestiaryDrawModifiers() {
				Velocity = 1f
			};
			NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, draw);
		}

		public override void SetDefaults() {
			NPC.width = 40;
			NPC.height = 88;
			NPC.damage = ClassicContactDamage;
			NPC.defense = 24;
			NPC.lifeMax = 9000;
			NPC.HitSound = SoundID.NPCHit1;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.value = Item.buyPrice(gold: 2);
			NPC.knockBackResist = 0.05f;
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

		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.Info.AddRange(new List<IBestiaryInfoElement> {
				new FlavorTextBestiaryInfoElement("Mods.Primordium.NPCs.LuminousAnomaly.Bestiary")
			});
		}

		public override float SpawnChance(NPCSpawnInfo spawnInfo) {
			if (!Main.hardMode || spawnInfo.Water || spawnInfo.Invasion || NPC.AnyNPCs(Type) || !spawnInfo.Player.InModBiome<LuminousCavernsBiome>())
				return 0f;

			return SpawnWeight;
		}

		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LumenShard>(), 1, 8, 14));
			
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
			if ((int)NPC.ai[0] == PhaseLaser && NPC.ai[1] < LaserTelegraphTicks && laserLocked)
				LuminousAnomalyLaser.DrawTelegraph(HeadPosition(), laserAim - laserSign * (LuminousAnomalyLaser.Arc * 0.5f));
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
			if (!CanFight(player)) {
				NPC.velocity.Y -= 0.2f;
				NPC.EncourageDespawn(10);
				return;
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
			if (phase == PhaseManifest && NPC.ai[1] % 10f == 0f)
				SpawnMotes(1 + (int)(unstable * 3f));
			else if (phase == PhaseFadeOut || phase == PhaseFadeIn)
				SpawnMotes(3 + (int)(unstable * 4f));
			else if (phase == PhaseLaser)
				Lighting.AddLight(HeadPosition(), 0.2f, 0.7f, 0.9f);
		}

		private bool CanFight(Player player) {
			return player.active && !player.dead && NPC.Distance(player.Center) < 2800f;
		}

		private void AdvanceManifest(Player player) {
			NPC.alpha = 0;
			NPC.dontTakeDamage = false;
			NPC.damage = contactDamage;

			NPC.ai[2] += 1f;
			if (NPC.ai[2] >= LaserInterval && (int)NPC.ai[2] % LaserInterval == 0) {
				laserLocked = false;
				NPC.velocity = Vector2.Zero;
				SetPhase(PhaseLaser);
				return;
			}

			float angle = NPC.ai[2] * 0.025f;
			float speed = MathHelper.Lerp(3.4f, 6.2f, Unstable);
			float distance = Vector2.Distance(player.Center, NPC.Center);
			Vector2 hover = player.Center;
			if (distance < 460f) {
				float radiusX = MathHelper.Lerp(150f, 240f, Unstable);
				float radiusY = MathHelper.Lerp(70f, 150f, Unstable);
				hover += new Vector2((float)System.Math.Cos(angle) * radiusX, -20f + (float)System.Math.Sin(angle * 0.8f) * radiusY);
				speed = MathHelper.Lerp(2.6f, 4.8f, Unstable);
			}

			Vector2 toHover = hover - NPC.Center;
			Vector2 desired = toHover.LengthSquared() < 144f ? Vector2.Zero : Vector2.Normalize(toHover) * speed;
			NPC.velocity = Vector2.Lerp(NPC.velocity, desired, 0.045f);
			if (NPC.velocity.LengthSquared() > (speed + 1.4f) * (speed + 1.4f))
				NPC.velocity = Vector2.Normalize(NPC.velocity) * (speed + 1.4f);
			if (System.Math.Abs(NPC.velocity.X) > 0.15f)
				NPC.direction = NPC.velocity.X > 0f ? 1 : -1;
			if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] % 60f == 0f)
				NPC.netUpdate = true;

			TryShoot(player);

			NPC.ai[1]++;
			float blinkInterval = MathHelper.Lerp(260f, 80f, Unstable);
			if (NPC.life * 2 < NPC.lifeMax)
				blinkInterval *= 0.5f;
			if (NPC.ai[1] < blinkInterval)
				return;

			SetPhase(PhaseFadeOut);
			if (!Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.45f, Pitch = -0.35f + Unstable * 0.5f }, NPC.Center);
		}

		private void TryShoot(Player player) {
			const float FullInterval = 210f;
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
			Vector2 velocity = Vector2.Normalize(aim.RotatedBy(Main.rand.NextFloat(-spread, spread))) * 7.6f;
			muzzle += Vector2.Normalize(velocity) * 12f;
			int damage = System.Math.Max(1, NPC.damage * ClassicBoltDamage / ClassicContactDamage);
			CombatUtilities.SpawnServerProjectile(NPC.GetSource_FromAI(), muzzle, velocity, ModContent.ProjectileType<LuminousAnomalyBolt>(), damage, 2f);
		}

		private void AdvanceLaser(Player player) {
			NPC.alpha = 0;
			NPC.dontTakeDamage = false;
			NPC.damage = contactDamage;
			NPC.velocity = Vector2.Zero;
			NPC.direction = player.Center.X >= NPC.Center.X ? 1 : -1;
			NPC.spriteDirection = NPC.direction;

			if (!laserLocked) {
				Vector2 toPlayer = player.Center - HeadPosition();
				if (toPlayer.LengthSquared() < 1f)
					toPlayer = new Vector2(NPC.direction, -0.15f);
				laserAim = toPlayer.ToRotation();
				laserSign = ((int)NPC.ai[2] / LaserInterval) % 2 == 0 ? 1f : -1f;
				laserLocked = true;
			}

			NPC.ai[1]++;
			float startAngle = laserAim - laserSign * (LuminousAnomalyLaser.Arc * 0.5f);
			if (NPC.ai[1] < LaserTelegraphTicks) {
				if (!Main.dedServ && NPC.ai[1] % 5f == 0f)
					SpawnBeamDust(startAngle);
				if (NPC.ai[1] == 1f && !Main.dedServ)
					SoundEngine.PlaySound(SoundID.Item15 with { Volume = 0.55f, Pitch = 0.2f }, HeadPosition());
				return;
			}

			if (NPC.ai[1] == LaserTelegraphTicks && Main.netMode != NetmodeID.MultiplayerClient) {
				int damage = System.Math.Max(1, NPC.damage * ClassicLaserDamage / ClassicContactDamage);
				CombatUtilities.SpawnServerProjectile(
					NPC.GetSource_FromAI(),
					HeadPosition(),
					Vector2.Zero,
					ModContent.ProjectileType<LuminousAnomalyLaser>(),
					damage,
					0f,
					NPC.whoAmI,
					laserSign,
					startAngle);
			}

			if (NPC.ai[1] >= LaserTelegraphTicks + LuminousAnomalyLaser.SweepTicks + 2)
				SetPhase(PhaseManifest);
		}

		private void SpawnBeamDust(float rotation) {
			LuminousAnomalyLaser.BeamSpan(HeadPosition(), rotation, LuminousAnomalyLaser.MaxLength, out float near, out float far);
			if (far - near < 8f)
				return;

			Vector2 origin = HeadPosition();
			Vector2 dir = rotation.ToRotationVector2();
			for (float distance = near; distance < far; distance += 28f) {
				Dust mote = Dust.NewDustDirect(origin + dir * distance, 0, 0, DustID.IceTorch);
				mote.noGravity = true;
				mote.velocity = dir * 0.4f;
				mote.scale = 0.9f;
				mote.noLight = false;
			}
		}

		// Head centroid on the unflipped sheet, measured from the feet where PreDraw anchors the sprite.
		public Vector2 HeadPosition() {
			Vector2 offset = new Vector2(-1.5f, -99f) * NPC.scale;
			if (NPC.spriteDirection > 0)
				offset.X = -offset.X;

			return NPC.Bottom + new Vector2(0f, NPC.gfxOffY) + offset;
		}

		private void SpawnChargeDust() {
			Vector2 head = HeadPosition();
			Dust mote = Dust.NewDustDirect(head, 0, 0, DustID.IceTorch);
			mote.noGravity = true;
			mote.velocity = Main.rand.NextVector2Circular(1.6f, 1.6f);
			mote.scale = 1.35f;
			mote.position = head + Main.rand.NextVector2Circular(10f, 8f);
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
