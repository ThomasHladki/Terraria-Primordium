using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Primordium.Content.Dusts
{
	public class OrbitShard : ModDust
	{
		public const int FrameSize = 10;
		public const int FrameCount = 4;

		public override void OnSpawn(Dust dust) {
			dust.noGravity = true;
			dust.noLight = true;
			dust.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
			int frame = Main.rand.Next(FrameCount);
			dust.frame = new Rectangle(0, frame * FrameSize, FrameSize, FrameSize);
		}

		public override bool Update(Dust dust) {
			dust.velocity = Vector2.Zero;
			dust.rotation += 0.05f;
			if (!Main.dedServ)
				Lighting.AddLight(dust.position, 0.14f, 0.30f, 0.36f);

			return false;
		}

		public override Color? GetAlpha(Dust dust, Color lightColor) => Color.White;
	}
}
