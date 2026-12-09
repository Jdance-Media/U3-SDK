////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;
using System.Collections.Generic;

namespace SDG.Unturned
{
	public class VehicleTier
	{
		private List<VehicleSpawn> _table;
		public List<VehicleSpawn> table => _table;

		//private string _name;
		//public string name
		//{
		//	get { return _name; }
		//}
		public string name;

		public float chance;

		[Obsolete("Marked for removal. Use AddVehicle(CachingBcAssetRef) instead.")]
		public void addVehicle(ushort id)
		{
			AddVehicle(new CachingBcAssetRef(EAssetType.VEHICLE, id));
		}

		public void AddVehicle(CachingBcAssetRef assetRef)
		{
			if (assetRef.IsEmpty || table.Count == byte.MaxValue)
			{
				return;
			}

			Asset asset = assetRef.Get();

			for (byte index = 0; index < table.Count; index++)
			{
				CachingBcAssetRef existing = table[index].vehicleRef;

				if (existing == assetRef || (asset != null && existing.IsReferenceTo(asset)))
				{
					return;
				}
			}

			table.Add(new VehicleSpawn(assetRef));
		}

		public void removeVehicle(byte index)
		{
			table.RemoveAt(index);
		}

		public VehicleTier(List<VehicleSpawn> newTable, string newName, float newChance)
		{
			_table = newTable;
			name = newName;

			chance = newChance;
		}
	}
}
