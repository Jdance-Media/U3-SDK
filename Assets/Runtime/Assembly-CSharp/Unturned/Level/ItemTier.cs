////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;
using System.Collections.Generic;

namespace SDG.Unturned
{
	public class ItemTier
	{
		private List<ItemSpawn> _table;
		public List<ItemSpawn> table => _table;

		//private string _name;
		//public string name
		//{
		//	get { return _name; }
		//}
		public string name;

		public float chance;

		[Obsolete("Marked for removal. Use AddItem(CachingBcAssetRef) instead.")]
		public void addItem(ushort id)
		{
			AddItem(new CachingBcAssetRef(EAssetType.ITEM, id));
		}

		public void AddItem(CachingBcAssetRef assetRef)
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

			table.Add(new ItemSpawn(assetRef));
		}

		public void removeItem(byte index)
		{
			table.RemoveAt(index);
		}

		public ItemTier(List<ItemSpawn> newTable, string newName, float newChance)
		{
			_table = newTable;
			name = newName;

			chance = newChance;
		}
	}
}
