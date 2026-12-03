using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Primordium.Common.Commands
{
	public class ExportVanillaBalanceCommand : ModCommand
	{
		public override CommandType Type => CommandType.Chat;

		public override string Command => "exportvanilla";

		public override string Description => "Write vanilla item and NPC statistics into the external reference library. Does not change those statistics.";

		public override void Action(CommandCaller caller, string input, string[] args) {
			string directory = Path.Combine(@"C:\TerrariaAssets\References", "balance");
			Directory.CreateDirectory(directory);
			var payload = new Dictionary<string, object> {
				["note"] = "Direct Item and NPC fields after content initialization. Expert and Master values are not these fields. Loot rules are not flattened. Other loaded mods can still change vanilla stats before this runs.",
				["items"] = ExportItems(),
				["npcs"] = ExportNpcs(),
			};
			string path = Path.Combine(directory, "vanilla-export.json");
			File.WriteAllText(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
			caller.Reply($"Wrote vanilla balance export to {path}");
		}

		private static List<Dictionary<string, object>> ExportItems() {
			var items = new List<Dictionary<string, object>>();
			for (int type = 1; type < ItemID.Count; type++) {
				Item item = ContentSamples.ItemsByType[type];
				bool equipment = item.headSlot > 0 || item.bodySlot > 0 || item.legSlot > 0 || item.accessory;
				if (item.damage <= 0 && item.defense <= 0 && !equipment)
					continue;
				items.Add(new Dictionary<string, object> {
					["id"] = type,
					["name"] = item.Name,
					["damage"] = item.damage,
					["damageType"] = item.DamageType.Name,
					["crit"] = item.crit,
					["useTime"] = item.useTime,
					["useAnimation"] = item.useAnimation,
					["reuseDelay"] = item.reuseDelay,
					["knockback"] = item.knockBack,
					["mana"] = item.mana,
					["shoot"] = item.shoot,
					["shootSpeed"] = item.shootSpeed,
					["autoReuse"] = item.autoReuse,
					["rare"] = item.rare,
					["value"] = item.value,
					["defense"] = item.defense,
					["headSlot"] = item.headSlot,
					["bodySlot"] = item.bodySlot,
					["legSlot"] = item.legSlot,
					["accessory"] = item.accessory,
					["width"] = item.width,
					["height"] = item.height,
				});
			}
			return items;
		}

		private static List<Dictionary<string, object>> ExportNpcs() {
			var npcs = new List<Dictionary<string, object>>();
			for (int type = 0; type < NPCID.Count; type++) {
				if (!ContentSamples.NpcsByNetId.TryGetValue(type, out NPC npc) || npc.lifeMax <= 0)
					continue;
				npcs.Add(new Dictionary<string, object> {
					["id"] = type,
					["name"] = npc.FullName,
					["lifeMax"] = npc.lifeMax,
					["damage"] = npc.damage,
					["defense"] = npc.defense,
					["knockBackResist"] = npc.knockBackResist,
					["width"] = npc.width,
					["height"] = npc.height,
					["aiStyle"] = npc.aiStyle,
					["boss"] = npc.boss,
					["value"] = npc.value,
				});
			}
			return npcs;
		}
	}
}
