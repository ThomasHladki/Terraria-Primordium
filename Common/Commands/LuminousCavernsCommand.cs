using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Primordium.Common.Systems;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Primordium.Common.Commands
{
	public class LuminousCavernsCommand : ModCommand
	{
		public override string Command => "luminous";

		public override CommandType Type => CommandType.Chat;

		public override string Usage => "/luminous [number|rift]";

		public override string Description => Language.GetTextValue("Mods.Primordium.Commands.Luminous.Description");

		public override void Action(CommandCaller caller, string input, string[] args) {
			Player player = caller.Player;
			IReadOnlyList<Rectangle> spots = LuminousCavernsWorldGen.Locate();
			if (player == null || !player.active || spots.Count == 0) {
				caller.Reply(Language.GetTextValue("Mods.Primordium.Commands.Luminous.None"));
				return;
			}

			bool insertRift = args.Length > 0 && args[0].Equals("rift", System.StringComparison.OrdinalIgnoreCase);
			string[] placeArgs = insertRift ? args[1..] : args;
			if (!TryIndex(placeArgs, spots.Count, player, spots, out int index)) {
				caller.Reply(Language.GetTextValue("Mods.Primordium.Commands.Luminous.Usage", spots.Count));
				return;
			}

			if (insertRift) {
				if (Main.netMode == NetmodeID.MultiplayerClient) {
					caller.Reply(Language.GetTextValue("Mods.Primordium.Commands.Luminous.RiftClient"));
					return;
				}

				if (!LuminousCavernsWorldGen.TryInsertRift(index, out string reason)) {
					if (LuminousCavernsWorldGen.TryGetRiftForBiome(index, out DormantRiftLocation existing)) {
						StandAt(player, existing);
						caller.Reply(Language.GetTextValue("Mods.Primordium.Commands.Luminous.RiftExists"));
						return;
					}

					caller.Reply(reason);
					return;
				}
			}

			if (LuminousCavernsWorldGen.TryGetRiftForBiome(index, out DormantRiftLocation rift)) {
				StandAt(player, rift);
				caller.Reply(insertRift
					? Language.GetTextValue("Mods.Primordium.Commands.Luminous.RiftPlaced", index + 1)
					: Language.GetTextValue("Mods.Primordium.Commands.Luminous.Arrived", index + 1, spots.Count));
				return;
			}

			LuminousCavernsWorldGen.TryStand(spots[index], out Point tile);
			player.Teleport(new Vector2(tile.X * 16, (tile.Y + 1) * 16 - player.height), TeleportationStyleID.TeleportationPotion);
			caller.Reply(Language.GetTextValue("Mods.Primordium.Commands.Luminous.Arrived", index + 1, spots.Count));
		}

		private static bool TryIndex(string[] args, int count, Player player, IReadOnlyList<Rectangle> spots, out int index) {
			if (args.Length == 0) {
				index = Nearest(player, spots);
				return true;
			}

			if (!int.TryParse(args[0], out int number) || number < 1 || number > count) {
				index = 0;
				return false;
			}

			index = number - 1;
			return true;
		}

		private static void StandAt(Player player, DormantRiftLocation rift) {
			int x = rift.Origin.X + rift.Width / 2;
			int floor = rift.Origin.Y + rift.Height;
			player.Teleport(new Vector2(x * 16, floor * 16 - player.height), TeleportationStyleID.TeleportationPotion);
		}

		private static int Nearest(Player player, IReadOnlyList<Rectangle> spots) {
			int best = 0;
			float bestDistance = float.MaxValue;
			Vector2 feet = player.Center / 16f;
			for (int i = 0; i < spots.Count; i++) {
				float dx = spots[i].Center.X - feet.X;
				float dy = spots[i].Center.Y - feet.Y;
				float distance = (dx * dx) + (dy * dy);
				if (distance < bestDistance) {
					bestDistance = distance;
					best = i;
				}
			}

			return best;
		}
	}
}
