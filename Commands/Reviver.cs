using KindredCommands.Commands.Converters;
using KindredCommands.Models;
using ProjectM;
using ProjectM.Network;
using Unity.Entities;
using VampireCommandFramework;

namespace KindredCommands.Commands;

internal class ReviveCommands
{

	[Command("revive", adminOnly: true)]
	public static void ReviveTargetCommand(ChatCommandContext ctx)
	{
		var charEntity = ctx.Event.SenderCharacterEntity;

		var entityInput = charEntity.Read<EntityInput>();
		if (entityInput.HoveredEntity != Entity.Null)
		{
			if (entityInput.HoveredEntity.Has<PlayerCharacter>())
			{
				var playerCharacter = entityInput.HoveredEntity.Read<PlayerCharacter>();
				var name = playerCharacter.Name;
				if (entityInput.HoveredEntity.Read<Health>().Value <= 0)
				{

					Helper.ReviveCharacter(entityInput.HoveredEntity, playerCharacter.UserEntity);
					ctx.Reply($"Reviveu {name}");
				}
				else
				{
					ctx.Reply($"{name} não está morto!");
				}
			}
			else
			{
				ctx.Reply("Entidade não é jogador");
			}
		}
		else
		{
			ctx.Reply("NO TARGET");
		}
	}

}
