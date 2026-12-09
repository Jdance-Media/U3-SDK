////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using Steamworks;

namespace SDG.Unturned
{
	public class CommandAnimal : Command
	{
		protected override void execute(CSteamID executorID, string parameter)
		{
			if (!Provider.isServer)
			{
				CommandWindow.LogError(localization.format("NotRunningErrorText"));
				return;
			}

			if (!Provider.hasCheats)
			{
				CommandWindow.LogError(localization.format("CheatsErrorText"));
				return;
			}

			string[] components = Parser.getComponentsFromSerial(parameter, '/');

			if (components.Length < 1 || components.Length > 3)
			{
				CommandWindow.LogError(localization.format("InvalidParameterErrorText"));
				return;
			}

			SteamPlayer player;
			bool isMe = false;
			if (!PlayerTool.tryGetSteamPlayer(components[0], out player))
			{
				player = PlayerTool.getSteamPlayer(executorID);

				if (player == null)
				{
					CommandWindow.LogError(localization.format("NoPlayerErrorText", components[0]));
					return;
				}
				else
				{
					isMe = true;
				}
			}

			string animalInput = components[isMe ? 0 : 1];
			if (!CachingBcAssetRef.TryParse(animalInput, EAssetType.ANIMAL, out CachingBcAssetRef animalRef))
			{
				CommandWindow.LogError(localization.format("InvalidAnimalIDErrorText", animalInput));
				return;
			}

			if (!AnimalManager.GiveAnimal(player.player, animalRef.Get<AnimalAsset>()))
			{
				CommandWindow.LogError(localization.format("NoAnimalIDErrorText", animalInput));
				return;
			}

			CommandWindow.Log(localization.format("AnimalText", player.playerID.playerName, animalInput));
		}

		public CommandAnimal(Local newLocalization)
		{
			localization = newLocalization;
			_command = localization.format("AnimalCommandText");
			_info = localization.format("AnimalInfoText");
			_help = localization.format("AnimalHelpText");
		}
	}
}
