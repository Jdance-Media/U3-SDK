////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;
using System.Collections.Generic;

namespace SDG.Unturned
{
	public class ZombieSlot
	{
		private List<ZombieCloth> _table;
		public List<ZombieCloth> table => _table;

		public float chance;

		[Obsolete("Marked for removal. Use AddCloth(CachingBcAssetRef) instead.")]
		public void addCloth(ushort id)
		{
			AddCloth(new CachingBcAssetRef(EAssetType.ITEM, id));
		}

		public void AddCloth(CachingBcAssetRef assetRef)
		{
			if (assetRef.IsEmpty || table.Count == byte.MaxValue)
			{
				return;
			}

			Asset asset = assetRef.Get();

			for (byte index = 0; index < table.Count; index++)
			{
				CachingBcAssetRef existing = table[index].itemRef;

				if (existing == assetRef || (asset != null && existing.IsReferenceTo(asset)))
				{
					return;
				}
			}

			table.Add(new ZombieCloth(assetRef));
		}

		public void removeCloth(byte index)
		{
			table.RemoveAt(index);
		}

		public ZombieSlot(float newChance, List<ZombieCloth> newTable)
		{
			_table = newTable;

			chance = newChance;
		}
	}
}
