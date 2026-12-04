using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Content.Projectiles
{
	/// <summary>
	/// A jagged tear drawn from the Luminous Anomaly's hand. It is purple while it draws, then cyan, and it can hit each player once.
	/// </summary>
	public class LuminousAnomalyRealityTear : ModProjectile
	{
		public const int DrawTicks = 30;
		public const int FadeTicks = 180;
		public const float Span = 1920f;

		private const int PointCount = 15;
		private const float HitThickness = 14f;

		private readonly bool[] struck = new bool[Main.maxPlayers];

		public override string Texture => "Primordium/Content/Projectiles/LuminousAnomalyBolt";

		public override void SetDefaults() {
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.penetrate = -1;
			Projectile.timeLeft = DrawTicks + FadeTicks;
			Projectile.alpha = 255;
		}

		public override void AI() {
			Projectile.velocity = Vector2.Zero;
			int elapsed = Elapsed;
			Projectile.hostile = elapsed >= DrawTicks;
			if (elapsed == DrawTicks && !Main.dedServ)
				SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.7f, Pitch = 0.15f }, Projectile.Center);

			if (Main.dedServ || elapsed >= DrawTicks + FadeTicks)
				return;

			float reveal = Reveal;
			Lighting.AddLight(Projectile.Center, Cyan ? 0.2f : 0.35f, Cyan ? 0.55f : 0.08f, Cyan ? 0.7f : 0.55f);
			for (int i = 0; i < PointCount; i += 3) {
				float along = Along(i);
				if (System.Math.Abs(along) > reveal)
					continue;

				Lighting.AddLight(Point(i), Cyan ? 0.08f : 0.2f, Cyan ? 0.3f : 0.05f, Cyan ? 0.4f : 0.35f);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
			if (!Cyan)
				return false;

			int who = PlayerIndex(targetHitbox);
			if (who >= 0 && struck[who])
				return false;

			float point = 0f;
			for (int i = 0; i < PointCount - 1; i++) {
				if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Point(i), Point(i + 1), HitThickness, ref point))
					return true;
			}

			return false;
		}

		public override void OnHitPlayer(Player target, Player.HurtInfo info) {
			if (target.whoAmI >= 0 && target.whoAmI < struck.Length)
				struck[target.whoAmI] = true;

			target.immune = true;
			target.immuneTime = 20;
		}

		public override bool PreDraw(ref Color lightColor) {
			float reveal = Reveal;
			float fade = Cyan ? Fade : 1f;
			if (fade <= 0.01f)
				return false;

			Color glow = (Cyan ? new Color(90, 230, 255) : new Color(168, 70, 255)) * (fade * (Cyan ? 0.9f : 0.8f));
			Color core = (Cyan ? new Color(245, 255, 255) : new Color(214, 150, 255)) * (fade * 0.85f);
			List<(Vector2 from, Vector2 to)> segments = VisibleSegments(reveal);
			SpriteBatch spriteBatch = Main.spriteBatch;
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			foreach ((Vector2 from, Vector2 to) in segments) {
				DrawSegment(from, to, glow, Cyan ? 7f : 4.5f);
				DrawSegment(from, to, core, Cyan ? 2.4f : 1.6f);
			}

			foreach ((Vector2 from, Vector2 to) in segments)
				LuminousAnomalyLaser.DrawEllipse(from - Main.screenPosition, Cyan ? 5f : 3.5f, Cyan ? 5f : 3.5f, glow * 0.65f);

			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
			return false;
		}

		private int Elapsed => DrawTicks + FadeTicks - Projectile.timeLeft;

		private bool Cyan => Elapsed >= DrawTicks;

		private float Fade => MathHelper.Clamp(1f - (Elapsed - DrawTicks) / (float)FadeTicks, 0f, 1f);

		private float Reveal => Cyan ? 1f : MathHelper.Clamp(Elapsed / (float)DrawTicks, 0f, 1f);

		private float Along(int index) => index / (float)(PointCount - 1) * 2f - 1f;

		private Vector2 Point(int index) {
			float along = Along(index);
			return new Vector2(Projectile.Center.X + along * (Span * 0.5f), Projectile.Center.Y + Jag(index));
		}

		private float Jag(int index) {
			if (index == PointCount / 2)
				return 0f;

			int hash = (int)Projectile.ai[1] * 31 + index * 17;
			hash = (hash ^ (hash >> 7)) * 13;
			float amplitude = 22f + System.Math.Abs(hash % 48);
			return (index % 2 == 0 ? -1f : 1f) * amplitude;
		}

		private List<(Vector2 from, Vector2 to)> VisibleSegments(float reveal) {
			List<(Vector2 from, Vector2 to)> segments = new();
			for (int i = 0; i < PointCount - 1; i++) {
				float start = Along(i);
				float end = Along(i + 1);
				float visibleStart = System.Math.Max(start, -reveal);
				float visibleEnd = System.Math.Min(end, reveal);
				if (visibleEnd <= visibleStart)
					continue;

				float span = end - start;
				Vector2 from = Vector2.Lerp(Point(i), Point(i + 1), (visibleStart - start) / span);
				Vector2 to = Vector2.Lerp(Point(i), Point(i + 1), (visibleEnd - start) / span);
				segments.Add((from, to));
			}

			return segments;
		}

		private static int PlayerIndex(Rectangle target) {
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player player = Main.player[i];
				if (player.active && player.Hitbox.Contains(target.Center))
					return i;
			}

			return -1;
		}

		private static void DrawSegment(Vector2 from, Vector2 to, Color color, float thickness) {
			Vector2 delta = to - from;
			float length = delta.Length();
			if (length < 1f)
				return;

			Texture2D pixel = TextureAssets.MagicPixel.Value;
			Main.spriteBatch.Draw(pixel, from - Main.screenPosition, new Rectangle(0, 0, 1, 1), color, delta.ToRotation(), new Vector2(0f, 0.5f), new Vector2(length, thickness), SpriteEffects.None, 0f);
		}
	}
}
