using KindredCommands.Models;
using ProjectM;
using Stunlock.Core;
using Unity.Entities;
using UnityEngine;
using VampireCommandFramework;

namespace KindredCommands.Commands;

internal static class BloodCommands
{
	
	[Command("bp", description: "", adminOnly: true)]
	public static void GiveBloodPotionCommand(ChatCommandContext ctx, BloodType type = BloodType.Frailed, float quality = 100f, int quantity = 1)
	{
		quality = Mathf.Clamp(quality, 0, 100);
		for (var i = 0; i < quantity; i++)
		{
			Entity entity = Helper.AddItemToInventory(ctx.Event.SenderCharacterEntity, new PrefabGUID(1223264867), 1);

			if(entity == Entity.Null)
			{
				ctx.Reply($"Entregue <color=#ff0>{i}</color> sangue <color=#ff0>{type}</color> de <color=#ff0>{quality}</color>%");
				ctx.Reply($"Inventário está cheio, não foi possível adicionar <color=#ff0>{quantity - i}</color> sangues");
				return;
			}

			var blood = new StoredBlood()
			{
				BloodQuality = quality,
				PrimaryBloodType = new PrefabGUID((int)type)
			};

			Core.EntityManager.SetComponentData(entity, blood);
		}
		ctx.Reply($"Entregue <color=#ff0>{quantity}</color> sangues <color=#ff0>{type}</color> de <color=#ff0>{quality}</color>%");
	}

	[Command("bps", description: "", adminOnly: true)]
	public static void GiveBloodMerlotCommand(ChatCommandContext ctx, BloodType primaryType = BloodType.Frailed, float primaryQuality = 100f, BloodType secondaryType = BloodType.Frailed, float secondaryQuality=100f, int secondaryTrait=1, int quantity = 1)
	{
		primaryQuality = Mathf.Clamp(primaryQuality, 0, 100);
		secondaryQuality = Mathf.Clamp(secondaryQuality, 0, 100);
		secondaryTrait = Mathf.Clamp(secondaryTrait, 1, 3);
		for (var i = 0; i < quantity; i++)
		{
			Entity entity = Helper.AddItemToInventory(ctx.Event.SenderCharacterEntity, new PrefabGUID(1223264867), 1);

			if (entity == Entity.Null)
			{
				ctx.Reply($"<color=white>Recebido <color=#3399FF>{i}</color> sangues <color=#3399FF>{primaryType}</color> de <color=#3399FF>{primaryQuality}</color>%"+
					      $"misto com <color=#3399FF>{secondaryType}</color> de <color=#3399FF>{secondaryQuality}</color>% e trait {secondaryTrait}");
				ctx.Reply($"<color=white>Inventário está cheio, não foi possível adicionar</color> <color=#3399FF>{quantity - i}</color> sangues");
				return;
			}

			var blood = new StoredBlood()
			{
				BloodQuality = primaryQuality,
				PrimaryBloodType = new PrefabGUID((int)primaryType),
				SecondaryBlood = new()
				{
					Quality = secondaryQuality,
					Type = new PrefabGUID((int)secondaryType),
					BuffIndex = (byte)(secondaryTrait - 1)
				}
			};

			Core.EntityManager.SetComponentData(entity, blood);
		}

		ctx.Reply($"Recebido <color=#3399FF>{quantity}</color> sangues <color=#3399FF>{primaryType}</color> <color=#3399FF>{primaryQuality}</color>%" +
				  $"misto com <color=#3399FF>{secondaryType}</color> <color=#3399FF>{secondaryQuality}</color>% e trait {secondaryTrait}");
	}
}