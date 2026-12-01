////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SDG.Unturned
{
	public static class NetItemIdRegistry
	{
		/// <summary>
		/// Increments the server counter and reserves a NetItemId.
		/// </summary>
		public static NetItemId Claim()
		{
			return new NetItemId(++_counter);
		}

		/// <summary>
		/// Increments the server counter by the size and reserves a range of NetItemIds.
		/// </summary>
		public static NetItemId ClaimBlock(uint size)
		{
			NetItemId result = new NetItemId(_counter + 1);
			_counter += size;
			return result;
		}

		public static ItemAsset Get(NetItemId key)
		{
			ItemAsset value;
			_idPairings.TryGetValue(key, out value);
			return value;
		}

		public static T GetAsset<T>(NetItemId key) where T : ItemAsset
		{
			ItemAsset value = Get(key);
			if (value != null)
			{
				if (value is T asset)
					return asset;
				else
					return null;
			}
			return null;
		}

		public static NetItemId GetId(Guid assetGuid)
		{
			NetItemId value;
			return _assetPairings.TryGetValue(assetGuid, out value) ? value : NetItemId.INVALID;
		}

		public static NetItemId GetId(ItemAsset asset)
		{
			return GetId(asset.GUID);
		}

		public static NetItemId GetIdFromLegacyId(ushort legacyId)
		{
			ItemAsset asset = Assets.find(EAssetType.ITEM, legacyId) as ItemAsset;
			if (asset == null)
				return NetItemId.INVALID;
			return GetId(asset);
		}


		public static void Clear()
		{
			_counter = 0;
			_idPairings.Clear();
			_assetPairings.Clear();
		}

		public static bool Release(NetItemId key)
		{
			ItemAsset asset;
			bool result = _idPairings.TryGetValue(key, out asset);
			_idPairings.Remove(key);
			if (result)
				_assetPairings.Remove(asset.GUID, out _);
			Log(result ? $"Released NetItemID {key}" : $"Released unused NetItemID {key}");
			return result;
		}

		/// <param name="state">Legacy state that includes dynamic ushort IDs.</param>
		/// <returns>State meant for savedata.</returns>
		public static byte[] ConvertToSavedataState(ItemAsset asset, byte[] state)
		{
			if (asset is ItemStorageAsset storage)
				return storage.ConvertStateToSavedata(state);
			else if (asset is ItemBarricadeAsset barricade)
				return barricade.ConvertStateToSavedata(state);
			else if (asset is ItemGunAsset gun)
				return gun.ConvertStateToSavedata(state);
			return state;
		}

		/// <param name="state">Legacy state that includes ushort IDs.</param>
		/// <returns>Legacy state for items that includes dynamic ushort IDs.</returns>
		public static byte[] ConvertToLegacyState(ItemAsset asset, byte[] state)
		{
			if (asset is ItemStorageAsset storage)
				return storage.ConvertStateFromSavedata(state);
			else if (asset is ItemBarricadeAsset barricade)
				return barricade.ConvertStateFromSavedata(state);
			else if (asset is ItemGunAsset gun)
				return gun.ConvertStateFromSavedata(state);
			return state;
		}

		// Jdance 2026-11-18: I will keep this under the same compiler flag for now. Not sure if a
		// LOG_NET_ITEM_ID flag is necessary.
		[System.Diagnostics.Conditional("LOG_NET_ID")]
		private static void Log(string message)
		{
			UnturnedLog.info(message);
		}

		private static uint _counter;

		private static Dictionary<NetItemId, ItemAsset> _idPairings = new Dictionary<NetItemId, ItemAsset>();

		private static Dictionary<Guid, NetItemId> _assetPairings = new Dictionary<Guid, NetItemId>();
	}
}
