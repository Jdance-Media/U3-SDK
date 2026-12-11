////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;

namespace SDG.Unturned
{
	public enum EItemOrigin
	{
		WORLD,  // false
		ADMIN,  // true
		CRAFT,  // new: crafted, different because canteens/fuel shouldn't be filled from crafting them
		NATURE  // same as admin for now
	}

	public static class EItemOriginEx
	{
		public static string ToStringPascalCase(this EItemOrigin origin)
		{
			switch (origin)
			{
				case EItemOrigin.WORLD:
					return "World";

				case EItemOrigin.ADMIN:
					return "Admin";

				case EItemOrigin.CRAFT:
					return "Craft";

				case EItemOrigin.NATURE:
					return "Nature";

				default:
					return origin.ToString();
			}
		}
	}

	public class Item
	{
		private ushort _id;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort id => _id;

		private Guid _guid;

		public Guid guid => _guid;

		public byte amount;
		public byte quality;

		/// <summary>
		/// Exposed for Rocket transition to modules backwards compatibility.
		/// </summary>
		public byte durability
		{
			get => quality;
			set => quality = value;
		}

		[Obsolete("Marked for removal. Use itemState. Read-only mirror.")]
		public byte[] state;

		public IItemState itemState { get; internal set; }

		/// <summary>
		/// Exposed for Rocket transition to modules backwards compatibility.
		/// </summary>
		[Obsolete("Marked for removal. Use itemState. Read-only mirror.")]
		public byte[] metadata
		{
			get => state;
			set => state = value;
		}

		public ItemAsset GetAsset()
		{
			return Assets.find<ItemAsset>(guid);
		}

		public T GetAsset<T>() where T : ItemAsset
		{
			return Assets.find<T>(guid);
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, bool).")]
		public Item(ushort newID, bool full) : this(newID, full ? EItemOrigin.ADMIN : EItemOrigin.WORLD)
		{ }

		public Item(ItemAsset asset, bool full) : this(asset, full ? EItemOrigin.ADMIN : EItemOrigin.WORLD)
		{ }

		public Item(Guid guid, bool full) : this(Assets.find<ItemAsset>(guid), full ? EItemOrigin.ADMIN : EItemOrigin.WORLD)
		{ }
		/// <summary>
		/// Ideally in a future rewrite asset overload will become the default rather than the overload taking legacy ID.
		/// </summary>
		public Item(ItemAsset asset, EItemOrigin origin)
		{

			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}

			_id = asset.id;
			_guid = asset.GUID;

			if (origin != EItemOrigin.WORLD)
			{
				amount = MathfEx.Max(asset.MaxAmountAsByte, 1);
			}
			else
			{
				amount = MathfEx.Max(asset.count, 1);
			}

			if (origin != EItemOrigin.WORLD || ShouldItemTypeSpawnAtFullQuality(asset.type))
			{
				quality = 100;
			}
			else
			{
				quality = MathfEx.Clamp(asset.quality, 0, 100);
			}

			itemState = asset.GetState(origin);
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, EItemOrigin).")]
		public Item(ushort newID, EItemOrigin origin)
		{
			_id = newID;

			ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
			_guid = asset?.GUID ?? Guid.Empty;

			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}

			if (origin != EItemOrigin.WORLD)
			{
				amount = MathfEx.Max(asset.MaxAmountAsByte, 1);
			}
			else
			{
				amount = MathfEx.Max(asset.count, 1);
			}

			if (origin != EItemOrigin.WORLD || ShouldItemTypeSpawnAtFullQuality(asset.type))
			{
				quality = 100;
			}
			else
			{
				quality = MathfEx.Clamp(asset.quality, 0, 100);
			}

			itemState = asset.GetState(origin);
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, bool, byte).")]
		public Item(ushort newID, bool full, byte newQuality) : this(newID, full ? EItemOrigin.ADMIN : EItemOrigin.WORLD, newQuality)
		{ }

		public Item(ItemAsset asset, bool full, byte newQuality) : this(asset, full ? EItemOrigin.ADMIN : EItemOrigin.WORLD, newQuality)
		{ }

		public Item(ItemAsset asset, EItemOrigin origin, byte newQuality)
		{
			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}

			_id = asset.id;
			_guid = asset.GUID;
			quality = newQuality;

			if (origin != EItemOrigin.WORLD)
			{
				amount = MathfEx.Max(asset.MaxAmountAsByte, 1);
			}
			else
			{
				amount = MathfEx.Max(asset.count, 1);
			}

			itemState = asset.GetState(origin);
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, EItemOrigin, byte).")]
		public Item(ushort newID, EItemOrigin origin, byte newQuality)
		{
			_id = newID;
			quality = newQuality;

			ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
			_guid = asset?.GUID ?? Guid.Empty;

			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}

			if (origin != EItemOrigin.WORLD)
			{
				amount = MathfEx.Max(asset.MaxAmountAsByte, 1);
			}
			else
			{
				amount = MathfEx.Max(asset.count, 1);
			}

			itemState = asset.GetState(origin);
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, byte, byte).")]
		public Item(ushort newID, byte newAmount, byte newQuality)
		{
			_id = newID;
			amount = newAmount;
			quality = newQuality;

			ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
			_guid = asset?.GUID ?? Guid.Empty;

			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}

			itemState = asset.GetState();
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		public Item(ItemAsset asset, byte newAmount, byte newQuality)
		{

			if (asset == null)
			{
				state = new byte[0]; // All code assumes state is not null.
				return;
			}
			_id = asset.id;
			_guid = asset.GUID;
			quality = newQuality;
			amount = newAmount;

			itemState = asset.GetState();
			state = itemState?.ToLegacyState() ?? new byte[0];
		}

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets. Use ctor (ItemAsset, byte, byte, IItemState).")]
		public Item(ushort newID, byte newAmount, byte newQuality, byte[] newState)
		{
			_id = newID;
			ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
			_guid = asset?.GUID ?? Guid.Empty;
			amount = newAmount;
			quality = newQuality;
			state = newState != null ? newState : new byte[0]; // All code assumes state is not null.
			itemState = asset?.GetState();
			itemState?.FromLegacyState(state);
		}

		public Item(ItemAsset asset, byte newAmount, byte newQuality, IItemState newState)
		{
			if (asset == null)
			{
				state = new byte[0];
				return;
			}

			_id = asset.id;
			_guid = asset.GUID;
			amount = newAmount;
			quality = newQuality;
			itemState = newState;
			state = newState?.ToLegacyState() ?? new byte[0];
		}

		internal Item(Guid newGuid, byte newAmount, byte newQuality, IItemState newState)
		{
			_guid = newGuid;
			amount = newAmount;
			quality = newQuality;
			itemState = newState;
			state = newState?.ToLegacyState() ?? new byte[0];
		}

		public override string ToString()
		{
			return id + " " + amount + " " + quality + " " + state.Length;
		}

		/// <summary>
		/// If true, item has 100% quality. If false, item has a random quality.
		/// </summary>
		private static bool ShouldItemTypeSpawnAtFullQuality(EItemType type)
		{
			if (!Provider.modeConfigData.Items.Has_Durability)
			{
				return true;
			}

			switch (type)
			{
				case EItemType.HAT:
				case EItemType.PANTS:
				case EItemType.SHIRT:
				case EItemType.MASK:
				case EItemType.BACKPACK:
				case EItemType.VEST:
				case EItemType.GLASSES:
					return Provider.modeConfigData.Items.Clothing_Spawns_At_Full_Quality;

				case EItemType.FOOD:
					return Provider.modeConfigData.Items.Food_Spawns_At_Full_Quality;

				case EItemType.WATER:
					return Provider.modeConfigData.Items.Water_Spawns_At_Full_Quality;

				case EItemType.GUN:
				case EItemType.MELEE:
					return Provider.modeConfigData.Items.Weapons_Spawn_At_Full_Quality;

				default:
					return Provider.modeConfigData.Items.Default_Spawns_At_Full_Quality;
			}
		}
	}
}
