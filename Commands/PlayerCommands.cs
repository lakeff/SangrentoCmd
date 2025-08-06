using System;
using System.Linq;
using System.Text.RegularExpressions;
using KindredCommands.Commands.Converters;
using ProjectM;
using ProjectM.Network;
using Stunlock.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using VampireCommandFramework;

namespace KindredCommands.Commands;

public static class PlayerCommands
{
	[Command("renomear", description: ".", adminOnly: true)]
	public static void RenameOther(ChatCommandContext ctx, FoundPlayer player, NewName newName)
	{
		Core.Players.RenamePlayer(player.Value.UserEntity, player.Value.CharEntity, newName.Name);
		ctx.Reply($"Renomeou {Format.B(player.Value.CharacterName.ToString())} -> {Format.B(newName.Name.ToString())}");
	}
	public record struct NewName(FixedString64Bytes Name);

	public class NewNameConverter : CommandArgumentConverter<NewName>
	{
		public override NewName Parse(ICommandContext ctx, string input)
		{
			if (!IsAlphaNumeric(input))
			{
				throw ctx.Error("Name must be alphanumeric.");
			}
			var newName = new NewName(input);
			if (newName.Name.utf8LengthInBytes > 20)
			{
				throw ctx.Error("Name too long.");
			}

			var userEntities = Helper.GetEntitiesByComponentType<User>();
			var lowerName = input.ToLowerInvariant();
			foreach (var userEntity in userEntities)
			{
				var user = userEntity.Read<User>();
				if (user.CharacterName.ToString().ToLowerInvariant().Equals(lowerName))
				{
					throw ctx.Error("Este nome já esta em uso!");
				}
			}
			userEntities.Dispose();

			return newName;
		}
		public static bool IsAlphaNumeric(string input)
		{
			return Regex.IsMatch(input, @"^[a-zA-Z0-9\[\]]+$");
		}
	}

	[Command("unbindplayer", description: "Unbinds a SteamID from a player's save.", adminOnly: true)]
	public static void UnbindPlayer(ChatCommandContext ctx, FoundPlayer player)
	{
		var userEntity = player.Value.UserEntity;
		var user = userEntity.Read<User>();
		ctx.Reply($"Unbound the player {user.CharacterName}");

		Helper.KickPlayer(userEntity);

		user = userEntity.Read<User>();
		user.PlatformId = 0;
		userEntity.Write(user);
	}

	[Command("swapplayers", description: "Switches the steamIDs of two players.", adminOnly: true)]
	public static void SwapPlayers(ChatCommandContext ctx, FoundPlayer player1, FoundPlayer player2)
	{
		var userEntity1 = player1.Value.UserEntity;
		var userEntity2 = player2.Value.UserEntity;
		var user1 = userEntity1.Read<User>();
		var user2 = userEntity2.Read<User>();

		Helper.KickPlayer(userEntity1);
		Helper.KickPlayer(userEntity2);

		ctx.Reply($"Swapped {user1.CharacterName} with {user2.CharacterName}");

		user1 = userEntity1.Read<User>();
		user2 = userEntity2.Read<User>();
		(user1.PlatformId, user2.PlatformId) = (user2.PlatformId, user1.PlatformId);
		userEntity1.Write(user1);
		userEntity2.Write(user2);
	}

	[Command("unlock", description: "Unlocks a player's skills, journal, etc.", adminOnly: true)]
	public static void UnlockPlayer(ChatCommandContext ctx, FoundPlayer player)
	{
		var User = player?.Value.UserEntity ?? ctx.Event.SenderUserEntity;
		var Character = player?.Value.CharEntity ?? ctx.Event.SenderCharacterEntity;

		try
		{
			var debugEventsSystem = Core.Server.GetExistingSystem<DebugEventsSystem>();
			var fromCharacter = new FromCharacter()
			{
				User = User,
				Character = Character
			};

			UnlockPlayer(fromCharacter);
			ctx.Reply($"Unlocked everything for {player?.Value.CharacterName ?? "you"}.");
		}
		catch (Exception e)
		{
			throw ctx.Error(e.ToString());
		}
	}

	public static DebugEventsSystem debugEventsSystem = Core.Server.GetExistingSystemManaged<DebugEventsSystem>();
	//public static SpellSchoolProgressionEventSystem spellSchoolProgressionEventSystem = Core.Server.GetExistingSystemManaged<SpellSchoolProgressionEventSystem>();

	public static void UnlockPlayer(FromCharacter fromCharacter)
	{
		debugEventsSystem.UnlockAllResearch(fromCharacter);
		debugEventsSystem.UnlockAllVBloods(fromCharacter);
		//debugEventsSystem.EnsureVBloodAbilitiesConverted(fromCharacter);
		debugEventsSystem.CompleteAllAchievements(fromCharacter);
		

		Helper.UnlockWaypoints(fromCharacter.User);
		Helper.RevealMapForPlayer(fromCharacter.User);

		var progressionEntity = fromCharacter.User.Read<ProgressionMapper>().ProgressionEntity.GetEntityOnServer();
		//UnlockAllSpellSchoolPassives(fromCharacter.User, fromCharacter.Character);
		//UnlockMusic(progressionEntity);
	}

	//[Command("unlockpassives", description: "Unlocks all spell school passives for a player.", adminOnly: true)]
	public static void UnlockPassives(ChatCommandContext ctx, FoundPlayer player=null)
	{
		var userEntity = player?.Value.UserEntity ?? ctx.Event.SenderUserEntity;
		var charEntity = player?.Value.CharEntity ?? ctx.Event.SenderCharacterEntity;
		var progressionEntity = userEntity.Read<ProgressionMapper>().ProgressionEntity.GetEntityOnServer();
		UnlockAllSpellSchoolPassives(userEntity, charEntity);
	}

	static void UnlockAllSpellSchoolPassives(Entity userEntity, Entity charEntity)
	{
		var passiveBuffer = Core.EntityManager.GetBuffer<UnlockedPassivesBuffer>(charEntity);
		var progressionEntity = userEntity.Read<ProgressionMapper>().ProgressionEntity.GetEntityOnServer();
		var progressionBuffer = Core.EntityManager.GetBuffer<UnlockedProgressionElement>(progressionEntity);
		var progressionArray = progressionBuffer.ToNativeArray(Allocator.Temp).ToArray();
		foreach (var item in Core.PrefabCollectionSystem._PrefabGuidToEntityMap)
		{
			if (!item.Key.LookupName().StartsWith("SpellPassive_"))
				continue;

			// Verify it's not already unlocked
			if (progressionArray.Where(x => x.UnlockedPrefab == item.Key).Any())
				continue;

			progressionBuffer.Add(new UnlockedProgressionElement()
			{
				UnlockedPrefab = item.Key
			});
		}
	}

	[Command("revealmapforallplayers", description: "Reveal the map for all players.", adminOnly: true)]
	public static void RevealMapForAllPlayers(ChatCommandContext ctx)
	{
		if(Core.ConfigSettings.RevealMapToAll)
		{
			ctx.Reply("Map is already revealed for all players.");
			return;
		}

		ctx.Reply("Revealing map to all players. Current logged in players will require a relog to see it.");
		Core.ConfigSettings.RevealMapToAll = true;
		var userEntities = Helper.GetEntitiesByComponentType<User>();
		foreach (var userEntity in userEntities)
		{
			Helper.RevealMapForPlayer(userEntity);
		}
	}

	[Command("teleport", description: "", adminOnly: true)]
	public static void Teleport(ChatCommandContext ctx, float x, float y, float z, FoundPlayer player=null)
	{
		var charEntity = player!=null ? player.Value.CharEntity : ctx.Event.SenderCharacterEntity;
		var pos = new float3(x, y, z);
		charEntity.Write(new Translation { Value = pos });
		charEntity.Write(new LastTranslation { Value = pos });
		ctx.Reply($"Teleportou {charEntity.Read<PlayerCharacter>().Name} para {pos}");
	}

	[Command("killplayer", description: "Kills the target player", adminOnly: true)]
	public static void KillPlayer(ChatCommandContext ctx, FoundPlayer player)
	{
		StatChangeUtility.KillEntity(Core.EntityManager, player.Value.CharEntity, ctx.Event.SenderCharacterEntity, Core.ServerTime, StatChangeReason.Default, true);
		ctx.Reply($"Killed {player.Value.CharacterName}");
	}


	[Command("staydown", description: "Downs the target player until they get revived- respawns will not get them up.", adminOnly: true)]
	public static void PermDownPlayer(ChatCommandContext ctx, FoundPlayer player)
	{
		Buffs.AddBuff(player.Value.UserEntity, player.Value.CharEntity, new PrefabGUID(-1992158531), -1, true);
		ctx.Reply($"Downed {player.Value.CharacterName}");
	}
}
