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
		public const int SweepTicks = 120;
		public const int TotalTicks = HoldTicks + SweepTicks;
		public const float MaxLength = 960f;
		public static readonly float Arc = MathHelper.ToRadians(60f);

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

		public override void OnSpawn(Terraria.DataStructures.IEntitySource source) {
			Projectile.timeLeft = HoldTicksFromAi + SweepTicks;
		}

		public override void AI() {
			int owner = (int)Projectile.ai[0];
			if (!TryGetOwner(owner, out NPC npc, out LuminousAnomaly anomaly)) {
				Projectile.Kill();
				return;
			}

			Projectile.Center = anomaly.HeadPosition();
			int hold = HoldTicksFromAi;
			int elapsed = hold + SweepTicks - Projectile.timeLeft;
			Projectile.rotation = Projectile.ai[2];
			if (elapsed > hold) {
				float sweep = MathHelper.Clamp((elapsed - hold) / (float)SweepTicks, 0f, 1f);
				Projectile.rotation += SweepSign * Arc * sweep;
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

			float scroll = (HoldTicksFromAi + SweepTicks - Projectile.timeLeft) * 5f;
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			DrawBeam(Projectile.Center, Projectile.rotation, near, far, scroll, Projectile.frame, new Color(90, 230, 255), 0.68f);
			DrawBeam(Projectile.Center, Projectile.rotation, near, far, scroll * 1.4f, Projectile.frame, new Color(245, 255, 255), 0.28f);
			Main.spriteBatch.End();
			Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		private int HoldTicksFromAi => System.Math.Max(0, (int)System.Math.Abs(Projectile.ai[1]) - 1);

		private float SweepSign => Projectile.ai[1] < 0f ? -1f : 1f;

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
			float phase = scroll % tile;
			float length = far - near;
			if (phase > 0.5f && phase < length) {
				Vector2 lead = origin + direction * near - Main.screenPosition;
				Main.spriteBatch.Draw(texture, lead, source, color, rotation, tileOrigin, new Vector2(phase / tile, thickness), SpriteEffects.None, 0f);
			}

			for (float distance = near + phase; distance < far; distance += tile) {
				float scaleX = System.Math.Min(1f, (far - distance) / tile);
				if (scaleX <= 0.02f)
					continue;

				Vector2 position = origin + direction * distance - Main.screenPosition;
				Main.spriteBatch.Draw(texture, position, source, color, rotation, tileOrigin, new Vector2(scaleX, thickness), SpriteEffects.None, 0f);
			}

			float radius = frameHeight * thickness * 0.5f;
			DrawEllipse(origin + direction * near - Main.screenPosition, radius, radius, color);
			DrawEllipse(origin + direction * far - Main.screenPosition, radius, radius, color);
		}

		internal static void DrawEllipse(Vector2 center, float radiusX, float radiusY, Color color) {
			if (radiusX < 0.5f || radiusY < 0.5f)
				return;

			Texture2D pixel = TextureAssets.MagicPixel.Value;
			int steps = System.Math.Clamp((int)System.Math.Ceiling(radiusY * 2f), 8, 400);
			float slice = radiusY * 2f / steps;
			Rectangle unit = new Rectangle(0, 0, 1, 1);
			for (int i = 0; i < steps; i++) {
				float yNorm = ((i + 0.5f) / steps) * 2f - 1f;
				float xNorm = (float)System.Math.Sqrt(System.Math.Max(0f, 1f - yNorm * yNorm));
				Vector2 position = new Vector2(center.X, center.Y + yNorm * radiusY);
				Main.spriteBatch.Draw(pixel, position, unit, color, 0f, new Vector2(0.5f, 0.5f), new Vector2(System.Math.Max(1f, xNorm * radiusX * 2f), slice + 1f), SpriteEffects.None, 0f);
			}
		}

		internal static void DrawEllipseRing(Vector2 center, float radiusX, float radiusY, float thickness, Color color) {
			if (radiusX < 0.5f || radiusY < 0.5f || thickness < 0.5f)
				return;

			Texture2D pixel = TextureAssets.MagicPixel.Value;
			int steps = System.Math.Clamp((int)(System.Math.Max(radiusX, radiusY) * 1.35f), 18, 220);
			Rectangle unit = new Rectangle(0, 0, 1, 1);
			float arc = MathHelper.TwoPi / steps;
			for (int i = 0; i < steps; i++) {
				float angle = i * arc;
				Vector2 position = center + new Vector2((float)System.Math.Cos(angle) * radiusX, (float)System.Math.Sin(angle) * radiusY);
				Main.spriteBatch.Draw(pixel, position, unit, color, angle, new Vector2(0.5f, 0.5f), new Vector2(arc * radiusX + 1.6f, thickness), SpriteEffects.None, 0f);
			}
		}
	}
}
