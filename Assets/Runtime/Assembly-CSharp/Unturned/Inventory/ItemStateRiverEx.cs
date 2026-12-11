////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;

namespace SDG.Unturned
{
	public static class ItemStateRiverEx
	{
		public static void WriteItemState(this River river, IItemState state)
		{
			if (state == null)
			{
				river.writeString(string.Empty);
				return;
			}

			river.writeString(state.GetType().FullName);
			state.Write(river);
		}

		public static IItemState ReadItemState(this River river)
		{
			string typeName = river.readString();
			if (string.IsNullOrEmpty(typeName))
			{
				return null;
			}

			Type type = typeof(IItemState).Assembly.GetType(typeName, false);
			if (type == null || type.IsAbstract || !typeof(IItemState).IsAssignableFrom(type))
			{
				UnturnedLog.error("Unable to read item state of unknown type \"" + typeName + "\". The rest of this save may be read incorrectly.");
				return null;
			}

			IItemState state = (IItemState) Activator.CreateInstance(type);
			state.Read(river);
			return state;
		}
	}
}
