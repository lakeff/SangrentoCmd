using System.Text;
using KindredCommands.Commands.Converters;
using ProjectM;
using ProjectM.Shared;
using Stunlock.Core;
using Unity.Entities;
using VampireCommandFramework;
using System.Collections.Generic;
using System.Collections;
using Unity.Transforms;
using UnityEngine;

namespace KindredCommands.Commands;
internal static class DurabilityCommands
{
	[CommandGroup("gear")]
	internal class GearCommands
	{
		[Command("reparar", description: "Repairs all gear.", adminOnly: true)]
		public static void RepairCommand(ChatCommandContext ctx, FoundPlayer player = null)
		{
			var targetEntity = player?.Value.CharEntity ?? ctx.Event.SenderCharacterEntity;

			Helper.RepairGear(targetEntity);
			ctx.Reply($"Gear repaired for {targetEntity.Read<PlayerCharacter>().Name}.");
		}

		[Command("quebrar", description: "Breaks all gear.", adminOnly: true)]
		public static void BreakGearCommand(ChatCommandContext ctx, FoundPlayer player = null)
		{
			var targetEntity = player?.Value.CharEntity ?? ctx.Event.SenderCharacterEntity;
			Helper.RepairGear(targetEntity, false);
			ctx.Reply($"Gear broken for {targetEntity.Read<PlayerCharacter>().Name}.");
		}

		[Command("repararall", description: "Repairs all gear within a range.", adminOnly: true)]
		public static void RepairAllCommand(ChatCommandContext ctx, float range = 10)
		{
			var senderPos = ctx.Event.SenderCharacterEntity.Read<LocalToWorld>().Position;
			var playerEntities = Helper.GetEntitiesByComponentType<PlayerCharacter>();
			foreach (var playerEntity in playerEntities)
			{
				var pos = playerEntity.Read<LocalToWorld>().Position;
				if (Vector3.Distance(senderPos, pos) > range) continue;
				Helper.RepairGear(playerEntity);
			}

			ctx.Reply($"<color=white>Todos equips foram</color> <color=#06D66B>REPARADOS:</color> {range}m.");
		}

		[Command("breakall", description: "Breaks all gear within a range.", adminOnly: true)]
		public static void BreakAllCommand(ChatCommandContext ctx, float range = 10)
		{
			var senderPos = ctx.Event.SenderCharacterEntity.Read<LocalToWorld>().Position;
			var playerEntities = Helper.GetEntitiesByComponentType<PlayerCharacter>();
			foreach (var playerEntity in playerEntities)
			{
				var pos = playerEntity.Read<LocalToWorld>().Position;
				if (Vector3.Distance(senderPos, pos) > range) continue;
				Helper.RepairGear(playerEntity, false);
			}

			ctx.Reply($"Gear broken for all players within {range}m.");
		}

		[Command("headgear", description: "Toggles headgear loss on death.", adminOnly: true)]
		public static void HeadgearBloodBoundCommand(ChatCommandContext ctx)
		{
			if(Core.GearService.ToggleHeadgearBloodbound())
			{
				ctx.Reply("Headgear will not be lost on death.");
			}
			else
			{
				ctx.Reply("Headgear will be lost on death.");
			}
		}
	}
}



