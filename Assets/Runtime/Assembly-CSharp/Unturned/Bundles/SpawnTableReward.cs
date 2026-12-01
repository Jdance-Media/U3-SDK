////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SDG.Unturned
{
	public struct SpawnTableRewardEnumerator : IEnumerable<ItemAsset>, IEnumerator<ItemAsset>
	{
		public SpawnTableRewardEnumerator(ushort tableID, int count)
		{
			this.tableID = tableID;
			this.tableGuid = Guid.Empty;
			assetID = 0;
			assetGuid = Guid.Empty;
			this.count = count;
			index = -1;
			currentAsset = null;
		}

		public SpawnTableRewardEnumerator(Guid tableGuid, int count)
		{
			this.tableGuid = tableGuid;
			this.tableID = 0;
			assetID = 0;
			assetGuid = Guid.Empty;
			this.count = count;
			index = -1;
			currentAsset = null;
		}

		[Obsolete("Marked for removal. Do not use legacy IDs to resolve assets.")]
		public ushort tableID;

		public Guid tableGuid;

		[Obsolete("Marked for removal. Do not use legacy IDs to resolve assets.")]
		public ushort assetID;

		public Guid assetGuid;
		public int count;
		public int index;

		public ItemAsset currentAsset;

		public ItemAsset Current => currentAsset;
		object IEnumerator.Current => currentAsset;

		public void Dispose()
		{ }

		public IEnumerator<ItemAsset> GetEnumerator()
		{
			return this;
		}

		public bool MoveNext()
		{
			while (++index < count)
			{
				currentAsset = tableGuid == Guid.Empty ? SpawnTableTool.Resolve(tableID, EAssetType.ITEM, OnGetSpawnTableErrorContext) as ItemAsset : SpawnTableTool.Resolve(tableGuid, EAssetType.ITEM, OnGetSpawnTableErrorContext) as ItemAsset;
				if (currentAsset != null)
				{
					return true;
				}
			}

			return false;
		}

		public void Reset()
		{
			index = -1;
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return this;
		}

		private string OnGetSpawnTableErrorContext()
		{
			return "consumable item";
		}
	}

	/// <summary>
	/// Nelson 2023-08-11: this probably should be rewritten a bit if used in the future
	/// because the error context currently assumes this is an item reward for consumables.
	/// </summary>
	public struct SpawnTableReward
	{
		public SpawnTableReward(ushort tableID, int min, int max)
		{
			this.tableID = tableID;
			this.tableGuid = Guid.Empty;
			this.min = min;
			this.max = max;
		}

		public SpawnTableReward(Guid tableGuid, int min, int max)
		{
			this.tableID = 0;
			this.tableGuid = tableGuid; 
			this.min = min;
			this.max = max;
		}

		public ushort tableID;

		public Guid tableGuid;
		public int min;
		public int max;

		public int count()
		{
			return Random.Range(min, max + 1);
		}

		public int count(float multiplier)
		{
			return Mathf.CeilToInt(count() * multiplier);
		}

		/// <summary>
		/// Resolve table as items and grant random number to player.
		/// </summary>
		public void grantItems(Player player, EItemOrigin itemOrigin, bool shouldAutoEquip)
		{
			foreach (ItemAsset itemAsset in spawn())
			{
				player.inventory.forceAddItem(new Item(itemAsset, itemOrigin), shouldAutoEquip, false);
			}
		}

		/// <summary>
		/// Resolve table as items and grant random number to player.
		/// </summary>
		public void grantItems(Player player, EItemOrigin itemOrigin, bool shouldAutoEquip, float countMultiplier)
		{
			foreach (ItemAsset itemAsset in spawn(countMultiplier))
			{
				player.inventory.forceAddItem(new Item(itemAsset, itemOrigin), shouldAutoEquip, false);
			}
		}

		/// <summary>
		/// Enumerate random number of valid item assets.
		/// </summary>
		public SpawnTableRewardEnumerator spawn()
		{
			return tableGuid == Guid.Empty ? new SpawnTableRewardEnumerator(tableID, count()) : new SpawnTableRewardEnumerator(tableGuid, count());
		}

		public SpawnTableRewardEnumerator spawn(float multiplier)
		{
			return tableGuid == Guid.Empty ? new SpawnTableRewardEnumerator(tableID, count(multiplier)) : new SpawnTableRewardEnumerator(tableGuid, count(multiplier));
		}
	}
}
