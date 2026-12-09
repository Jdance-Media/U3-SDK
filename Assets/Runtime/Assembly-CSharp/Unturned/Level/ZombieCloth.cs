////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
namespace SDG.Unturned
{
	public class ZombieCloth
	{
		[System.Obsolete("Marked for removal. Use itemRef.")]
		public ushort item => _itemRef.LegacyId != 0 ? _itemRef.LegacyId : GetAsset()?.id ?? 0;

		private CachingBcAssetRef _itemRef;

		public CachingBcAssetRef itemRef => _itemRef;

		[System.Obsolete("Marked for removal. Use version that takes CachingBcAssetRef.")]
		public ZombieCloth(ushort newItem)
		{
			_itemRef = new CachingBcAssetRef(EAssetType.ITEM, newItem);
		}

		public ZombieCloth(CachingBcAssetRef newItemRef)
		{
			_itemRef = newItemRef;
		}

		public ItemAsset GetAsset()
		{
			return _itemRef.Get<ItemAsset>();
		}
	}
}
