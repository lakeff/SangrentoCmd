using System;
using ProjectM.Network;
using VampireCommandFramework;

namespace KindredCommands.Commands;
internal static class PingCommands
{
	[Command("ping", shortHand: "p", description: "")]
	public static void PingCommand(ChatCommandContext ctx, string mode = "")
	{
		if (mode is null)
		{
			throw new ArgumentNullException(nameof(mode));
		}

		var ping = ctx.Event.SenderCharacterEntity.Read<Latency>().Value * 1000;
		ctx.Reply($"<color=white> Seu ping é</color> <color=#3399FF>{ping:0}</color> <color=white>ta liso po!</color>");
	}
}
