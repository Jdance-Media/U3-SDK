////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using UnityEngine;

namespace SDG.Unturned
{
	public class ItemFuelAsset : ItemAsset
	{
		protected AudioClip _use;
		public AudioClip use => _use;

		protected ushort _fuel;
		public ushort fuel => _fuel;

		public bool shouldDeleteAfterFillingTarget
		{
			get;
			protected set;
		}

		private bool shouldAlwaysSpawnFull;

		public override byte[] getState(EItemOrigin origin)
		{
			return GetState(origin).ToLegacyState();
		}

		public override IItemState GetState(EItemOrigin origin)
		{
			FuelState fuelState = new FuelState();

			if (origin == EItemOrigin.ADMIN || shouldAlwaysSpawnFull)
			{
				fuelState.amount = _fuel;
			}
			return fuelState;
		}

		public override void BuildDescription(ItemDescriptionBuilder builder, Item itemInstance)
		{
			base.BuildDescription(builder, itemInstance);

			if (itemInstance != null)
			{
				ushort stateFuel = itemInstance.itemState is FuelState fuelState ? fuelState.amount : (ushort) 0;
				float percentage = (float) stateFuel / (float) fuel;
				builder.Append(PlayerDashboardInventoryUI.localization.format("ItemDescription_FuelAmountWithCapacity", stateFuel, fuel, percentage.ToString("P")), DescSort_Important);
			}
		}

		public override void PopulateAsset(in PopulateAssetParameters p)
		{
			base.PopulateAsset(in p);

			_use = p.bundle.load<AudioClip>("Use");

			_fuel = p.data.ParseUInt16("Fuel");
			shouldDeleteAfterFillingTarget = p.data.ParseBool("Delete_After_Filling_Target");
			shouldAlwaysSpawnFull = p.data.ParseBool("Always_Spawn_Full");
		}
	}
}
