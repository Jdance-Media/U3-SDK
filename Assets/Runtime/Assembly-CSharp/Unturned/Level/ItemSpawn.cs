////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;

namespace SDG.Unturned
{
	public class ItemSpawn
	{
		[Obsolete("Marked for removal. Use GetAsset.")]
		public ushort item => _itemRef.LegacyId != 0 ? _itemRef.LegacyId : GetAsset()?.id ?? 0;

		public CachingBcAssetRef itemRef => _itemRef;
		private CachingBcAssetRef _itemRef;

		public ItemAsset GetAsset()
		{
			return _itemRef.Get<ItemAsset>();
		}

		[Obsolete("Marked for removal. Use version that takes CachingBcAssetRef.")]
		public ItemSpawn(ushort newItem)
		{
			_itemRef = new CachingBcAssetRef(EAssetType.ITEM, newItem);
		}

		public ItemSpawn(CachingBcAssetRef newItemRef)
		{
			_itemRef = newItemRef;
		}
	}
}
