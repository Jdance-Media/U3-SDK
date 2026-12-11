////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using System;

namespace SDG.Unturned
{
	public static class ItemPakEx
	{
		public static bool WriteItem(this NetPakWriter writer, Item item)
		{
			bool hasItem = item != null && item.guid != Guid.Empty;
			bool success = writer.WriteBit(hasItem);
			if (!hasItem)
			{
				return success;
			}

			success &= writer.WriteGuid(item.guid);
			success &= writer.WriteUInt8(item.amount);
			success &= writer.WriteUInt8(item.quality);

			IItemState state = item.itemState;

			success &= writer.WriteBit(state != null);
			if (state != null)
			{
				success &= writer.WriteItemState(state);
			}

			return success;
		}

		public static bool ReadItem(this NetPakReader reader, out Item item)
		{
			item = null;

			bool success = reader.ReadBit(out bool hasItem);
			if (!success || !hasItem)
			{
				return success;
			}

			success &= reader.ReadGuid(out Guid guid);
			success &= reader.ReadUInt8(out byte amount);
			success &= reader.ReadUInt8(out byte quality);
			success &= reader.ReadBit(out bool hasState);
			if (!success)
			{
				return false;
			}

			ItemAsset asset = Assets.find<ItemAsset>(guid);
			IItemState state = null;
			if (hasState)
			{
				state = CreateState(asset);
				success &= reader.ReadItemState(state);
			}

			if (asset != null)
			{
				item = new Item(asset, amount, quality, state);
			}

			return success;
		}

		public static IItemState CreateState(ItemAsset asset)
		{
			switch (asset)
			{
				case ItemGunAsset _:
					return new GunState();

				case ItemRefillAsset _:
					return new RefillState();

				case ItemFuelAsset _:
					return new FuelState();

				case ItemGlassesAsset glassesAsset:
					if (glassesAsset.vision != ELightingVision.NONE)
					{
						return new GlassesState();
					}
					return null;

				case ItemMeleeAsset meleeAsset:
					if (meleeAsset.isLight)
					{
						return new MeleeState();
					}
					return null;

				case ItemBarricadeAsset barricadeAsset:
					return CreateBarricadeState(barricadeAsset.build);

				default:
					return null;
			}
		}

		private static IItemState CreateBarricadeState(EBuild build)
		{
			switch (build)
			{
				case EBuild.DOOR:
				case EBuild.GATE:
				case EBuild.SHUTTER:
				case EBuild.HATCH:
					return new DoorState();

				case EBuild.BED:
					return new BedState();

				case EBuild.STORAGE:
				case EBuild.STORAGE_WALL:
				case EBuild.SENTRY:
				case EBuild.SENTRY_FREEFORM:
					return new StorageState();

				case EBuild.FARM:
					return new FarmState();

				case EBuild.TORCH:
				case EBuild.CAMPFIRE:
				case EBuild.OVEN:
					return new FireState();

				case EBuild.SPOT:
				case EBuild.CAGE:
				case EBuild.SAFEZONE:
				case EBuild.OXYGENATOR:
					return new PowerState();

				case EBuild.BARREL_RAIN:
					return new RainBarrelState();

				case EBuild.OIL:
					return new OilState();

				case EBuild.TANK:
					return new TankState();

				case EBuild.GENERATOR:
					return new GeneratorState();

				case EBuild.LIBRARY:
					return new LibraryState();

				case EBuild.SIGN:
				case EBuild.SIGN_WALL:
				case EBuild.NOTE:
					return new SignState();

				case EBuild.STEREO:
					return new StereoState();

				case EBuild.MANNEQUIN:
					return new MannequinState();

				default:
					return null;
			}
		}
	}
}
