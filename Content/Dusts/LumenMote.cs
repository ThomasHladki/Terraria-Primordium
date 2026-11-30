using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Primordium.Content.Dusts
{
	public class LumenMote : ModDust
	{
		public const int FrameSize = 8;
		public const int FrameCount = 6;

		public struct State
		{
			public Vector2 Drift;
			public bool Lit;
			public bool Held;
		}

		public override void OnSpawn(Dust dust) {
			dust.noGravity = true;
			dust.noLight = true;
			dust.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
			int frame = Main.rand.Next(FrameCount);
			dust.frame = new Rectangle(0, frame * FrameSize, FrameSize, FrameSize);
		}

		public override bool Update(Dust dust) {
			State state = dust.customData is State stored ? stored : new State { Drift = new Vector2(0.12f, -0.02f) };
			if (state.Held) {
				dust.velocity = Vector2.Zero;
				dust.rotation += 0.05f;
				if (state.Lit && !Main.dedServ)
					Lighting.AddLight(dust.position, dust.color.ToVector3() * 0.08f);
				return false;
			}

			float sway = (float)System.Math.Sin((Main.GameUpdateCount + dust.dustIndex * 17f) * 0.04f);
			dust.velocity = state.Drift + new Vector2(sway * 0.05f, sway * 0.03f);
			dust.position += dust.velocity;
			dust.rotation += state.Drift.X * 0.02f;
			dust.alpha += 1;
			if (state.Lit && !Main.dedServ) {
				float fade = 1f - dust.alpha / 255f;
				Lighting.AddLight(dust.position, dust.color.ToVector3() * (0.1f * fade * dust.scale));
			}

			if (dust.alpha >= 250 || dust.scale < 0.2f) {
				dust.active = false;
			}

			return false;
		}
	}
}
