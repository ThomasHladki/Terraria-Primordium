using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Primordium.Content.NPCs;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// Sweeping cyan beam from the Luminous Anomaly. It turns through a short arc and stops at solid blocks.
	/// </summary>
	public class LuminousAnomalyLaser : ModProjectile
	{
		public const int HoldTicks = 60;
		public const int SweepTicks = 140;
		public const int TotalTicks = HoldTicks + SweepTicks;
		public const float MaxLength = 960f;
		public static readonly float Arc = MathHelper.ToRadians(50f);

		private const int FrameCount = 4;
		private const float HitThickness = 4f;

		public override void SetStaticDefaults() {
			Main.projFrames[Type] = FrameCount;
		}

		public override void SetDefaults() {
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = TotalTicks;
			Projectile.alpha = 0;
		}

		public override void AI() {
			int owner = (int)Projectile.ai[0];
			if (!TryGetOwner(owner, out NPC npc, out LuminousAnomaly anomaly)) {
				Projectile.Kill();
				return;
			}

			Projectile.Center = anomaly.HeadPosition();
			int elapsed = TotalTicks - Projectile.timeLeft;
			Projectile.rotation = Projectile.ai[2];
			if (elapsed > HoldTicks) {
				float sweep = MathHelper.Clamp((elapsed - HoldTicks) / (float)SweepTicks, 0f, 1f);
				Projectile.rotation += Projectile.ai[1] * Arc * sweep;
			}

			Projectile.frame = (elapsed / 5) % FrameCount;
			BeamSpan(Projectile.Center, Projectile.rotation, MaxLength, out float near, out float far);
			Projectile.localAI[0] = near;
			Projectile.localAI[1] = far;

			if (Main.dedServ)
				return;

			if (far - near < 8f)
				return;

			Vector2 dir = Projectile.rotation.ToRotationVector2();
			Lighting.AddLight(Projectile.Center + dir * near, 0.15f, 0.55f, 0.7f);
			Lighting.AddLight(Projectile.Center + dir * ((near + far) * 0.5f), 0.1f, 0.4f, 0.55f);
			if (far < MaxLength - 8f && Main.rand.NextBool(2)) {
				Dust hit = Dust.NewDustDirect(Projectile.Center + dir * far, 0, 0, DustID.IceTorch);
				hit.noGravity = true;
				hit.velocity = dir * -1.2f + Main.rand.NextVector2Circular(1.2f, 1.2f);
				hit.scale = 1.3f;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			float near = Projectile.localAI[0];
			float far = Projectile.localAI[1];
			if (far - near < 8f)
				return false;

			Vector2 dir = Projectile.rotation.ToRotationVector2();
			float point = 0f;
			return Collision.CheckAABBvLineCollision(
				targetHitbox.TopLeft(),
				targetHitbox.Size(),
				Projectile.Center + dir * near,
				Projectile.Center + dir * far,
				HitThickness,
				ref point);
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info) {
			target.immune = true;
			target.immuneTime = 40;
		}

		public override bool PreDraw(ref Color lightColor) {
			float near = Projectile.localAI[0];
			float far = Projectile.localAI[1];
			if (far - near < 8f)
				return false;

			float scroll = (TotalTicks - Projectile.timeLeft) * 5f;
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			DrawBeam(Projectile.Center, Projectile.rotation, near, far, scroll, Projectile.frame, new Color(90, 230, 255), 0.68f);
			DrawBeam(Projectile.Center, Projectile.rotation, near, far, scroll * 1.4f, Projectile.frame, new Color(245, 255, 255), 0.28f);
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		public static void BeamSpan(Vector2 origin, float rotation, float maxLength, out float near, out float far) {
			Vector2 dir = rotation.ToRotationVector2();
			near = 0f;
			if (HitsSolid(origin)) {
				near = maxLength;
				for (float distance = 4f; distance < 240f && distance < maxLength; distance += 4f) {
					if (!HitsSolid(origin + dir * distance)) {
						near = distance;
						break;
					}
				}

				if (near >= maxLength || HitsSolid(origin + dir * near)) {
					far = near;
					return;
				}
			}

			far = maxLength;
			for (float distance = near + 4f; distance <= maxLength; distance += 4f) {
				if (HitsSolid(origin + dir * distance)) {
					far = distance;
					return;
				}
			}
		}

		private static bool TryGetOwner(int owner, out NPC npc, out LuminousAnomaly anomaly) {
			npc = null;
			anomaly = null;
			if (owner < 0 || owner >= Main.maxNPCs)
				return false;

			npc = Main.npc[owner];
			if (!npc.active || npc.ModNPC is not LuminousAnomaly found || !found.ChannelingBeam)
				return false;

			anomaly = found;
			return true;
		}

		private static bool HitsSolid(Vector2 world) {
			int x = (int)(world.X / 16f);
			int y = (int)(world.Y / 16f);
			if (!WorldGen.InWorld(x, y, 8))
				return true;

			return WorldGen.SolidTile(x, y);
		}

		private static void DrawBeam(Vector2 origin, float rotation, float near, float far, float scroll, int frame, Color color, float thickness) {
			Texture2D texture = TextureAssets.Projectile[ModContent.ProjectileType<LuminousAnomalyLaser>()].Value;
			int frameHeight = texture.Height / FrameCount;
			Rectangle source = new Rectangle(0, frame * frameHeight, texture.Width, frameHeight);
			Vector2 tileOrigin = new Vector2(0f, frameHeight / 2f);
			Vector2 direction = rotation.ToRotationVector2();
			float tile = texture.Width;
			float start = near + (scroll % tile);
			for (float distance = start; distance < far - thickness * 2f; distance += tile) {
				float scaleX = System.Math.Min(1f, (far - distance) / tile);
				if (scaleX <= 0.02f)
					continue;

				Vector2 position = origin + direction * distance - Main.screenPosition;
				Main.spriteBatch.Draw(texture, position, source, color, rotation, tileOrigin, new Vector2(scaleX, thickness), SpriteEffects.None, 0f);
			}

			Vector2 flare = origin + direction * near - Main.screenPosition;
			Main.spriteBatch.Draw(texture, flare, source, color, rotation, new Vector2(frameHeight / 2f, frameHeight / 2f), thickness * 1.15f, SpriteEffects.None, 0f);
			DrawRoundedBeamEnd(texture, origin + direction * far - Main.screenPosition, source, frameHeight, color, thickness);
		}

		private static void DrawRoundedBeamEnd(Texture2D texture, Vector2 tip, Rectangle source, int frameHeight, Color color, float thickness) {
			int capSize = System.Math.Min(texture.Width, frameHeight);
			Rectangle cap = new Rectangle(source.X, source.Y, capSize, capSize);
			Vector2 capOrigin = cap.Size() / 2f;
			float radius = thickness * 0.92f;
			Main.spriteBatch.Draw(texture, tip, cap, color * 0.65f, 0f, capOrigin, radius * 1.55f, SpriteEffects.None, 0f);
			Main.spriteBatch.Draw(texture, tip, cap, color, 0f, capOrigin, radius, SpriteEffects.None, 0f);
			Main.spriteBatch.Draw(texture, tip, cap, Color.White * 0.8f, 0f, capOrigin, radius * 0.42f, SpriteEffects.None, 0f);
		}
	}
}
