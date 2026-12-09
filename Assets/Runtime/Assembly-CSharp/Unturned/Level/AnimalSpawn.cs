////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;

namespace SDG.Unturned
{
	public class AnimalSpawn
	{
		[Obsolete("Marked for removal. Use GetAsset.")]
		public ushort animal => _animalRef.LegacyId != 0 ? _animalRef.LegacyId : GetAsset()?.id ?? 0;

		public CachingBcAssetRef animalRef => _animalRef;
		private CachingBcAssetRef _animalRef;

		public AnimalAsset GetAsset()
		{
			return _animalRef.Get<AnimalAsset>();
		}

		public AnimalSpawn(ushort newAnimal)
		{
			_animalRef = new CachingBcAssetRef(EAssetType.ANIMAL, newAnimal);
		}

		public AnimalSpawn(CachingBcAssetRef newAnimalRef)
		{
			_animalRef = newAnimalRef;
		}
	}
}
