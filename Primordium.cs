using System.IO;
using Primordium.Common.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium
{
	public class Primordium : Mod
	{
		public override void HandlePacket(BinaryReader reader, int whoAmI) {
			byte message = reader.ReadByte();
			if (message == LuminousAnomalySystem.NetSummon && Main.netMode == NetmodeID.Server)
				LuminousAnomalySystem.HandleSummon(whoAmI);
		}
	}
}
