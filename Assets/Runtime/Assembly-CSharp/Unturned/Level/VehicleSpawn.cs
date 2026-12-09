////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;

namespace SDG.Unturned
{
	public class VehicleSpawn
	{
		[Obsolete("Marked for removal. Use GetAsset.")]
		public ushort vehicle => _vehicleRef.LegacyId != 0 ? _vehicleRef.LegacyId : GetAsset()?.id ?? 0;

		public CachingBcAssetRef vehicleRef => _vehicleRef;
		private CachingBcAssetRef _vehicleRef;


		public Asset GetAsset()
		{
			return _vehicleRef.Get();
		}

		public VehicleSpawn(ushort newVehicle)
		{
			_vehicleRef = new CachingBcAssetRef(EAssetType.VEHICLE, newVehicle);
		}

		public VehicleSpawn(CachingBcAssetRef newVehicleRef)
		{
			_vehicleRef = newVehicleRef;
		}
	}
}
