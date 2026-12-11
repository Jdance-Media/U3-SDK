////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using Steamworks;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SDG.Unturned
{
	public class Character
	{
		[Obsolete("Marked for removal. Use shirtAsset instead.  Writing this field no longer has any effect.")]
		public ushort shirt;

		private AssetReference<ItemShirtAsset> _shirtRef;

		public AssetReference<ItemShirtAsset> shirtRef
		{
			get => _shirtRef;
			set
			{
				_shirtRef = value;
				shirt = value.Find()?.id ?? 0;
			}
		}

		public ItemShirtAsset shirtAsset
		{
			get => _shirtRef.Find();
			set => shirtRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use pantsAsset instead. Writing this field no longer has any effect.")]
		public ushort pants;

		private AssetReference<ItemPantsAsset> _pantsRef;

		public AssetReference<ItemPantsAsset> pantsRef
		{
			get => _pantsRef;
			set
			{
				_pantsRef = value;
				pants = value.Find()?.id ?? 0;
			}
		}

		public ItemPantsAsset pantsAsset
		{
			get => _pantsRef.Find();
			set => pantsRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use hatAsset instead. Writing this field no longer has any effect.")]
		public ushort hat;

		private AssetReference<ItemHatAsset> _hatRef;

		public AssetReference<ItemHatAsset> hatRef
		{
			get => _hatRef;
			set
			{
				_hatRef = value;
				hat = value.Find()?.id ?? 0;
			}
		}

		public ItemHatAsset hatAsset
		{
			get => _hatRef.Find();
			set => hatRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use backpackAsset instead. Writing this field no longer has any effect.")]
		public ushort backpack;

		private AssetReference<ItemBackpackAsset> _backpackRef;

		public AssetReference<ItemBackpackAsset> backpackRef
		{
			get => _backpackRef;
			set
			{
				_backpackRef = value;
				backpack = value.Find()?.id ?? 0;
			}
		}

		public ItemBackpackAsset backpackAsset
		{
			get => _backpackRef.Find();
			set => backpackRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use vestAsset instead. Writing this field no longer has any effect.")]
		public ushort vest;

		private AssetReference<ItemVestAsset> _vestRef;

		public AssetReference<ItemVestAsset> vestRef
		{
			get => _vestRef;
			set
			{
				_vestRef = value;
				vest = value.Find()?.id ?? 0;
			}
		}

		public ItemVestAsset vestAsset
		{
			get => _vestRef.Find();
			set => vestRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use maskAsset instead. Writing this field no longer has any effect.")]
		public ushort mask;

		private AssetReference<ItemMaskAsset> _maskRef;

		public AssetReference<ItemMaskAsset> maskRef
		{
			get => _maskRef;
			set
			{
				_maskRef = value;
				mask = value.Find()?.id ?? 0;
			}
		}

		public ItemMaskAsset maskAsset
		{
			get => _maskRef.Find();
			set => maskRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use glassesAsset instead. Writing this field no longer has any effect.")]
		public ushort glasses;

		private AssetReference<ItemGlassesAsset> _glassesRef;

		public AssetReference<ItemGlassesAsset> glassesRef
		{
			get => _glassesRef;
			set
			{
				_glassesRef = value;
				glasses = value.Find()?.id ?? 0;
			}
		}

		public ItemGlassesAsset glassesAsset
		{
			get => _glassesRef.Find();
			set => glassesRef = value.ToReference();
		}


		public ulong packageShirt;
		public ulong packagePants;
		public ulong packageHat;
		public ulong packageBackpack;
		public ulong packageVest;
		public ulong packageMask;
		public ulong packageGlasses;

		private AssetReference<ItemAsset> _primaryRef;

		public AssetReference<ItemAsset> primaryRef
		{
			get => _primaryRef;
			set
			{
				_primaryRef = value;
				primaryItem = value.Find()?.id ?? 0;
			}
		}

		public ItemAsset primaryAsset
		{
			get => _primaryRef.Find();
			internal set => primaryRef = value.ToReference();
		}

		[Obsolete("Marked for removal. Use primaryAsset instead. Read-only mirror.")]
		public ushort primaryItem;

		[Obsolete("Marked for removal. Use primaryItemState instead. Read-only mirror.")]
		public byte[] primaryState;

		public IItemState primaryItemState { get; set; }


		private AssetReference<ItemAsset> _secondaryRef;

		public AssetReference<ItemAsset> secondaryRef
		{
			get => _secondaryRef;
			set
			{
				_secondaryRef = value;
				secondaryItem = value.Find()?.id ?? 0;
			}
		}

		public ItemAsset secondaryAsset
		{
			get => _secondaryRef.Find();
			internal set => secondaryRef = value.ToReference();
		}
		[Obsolete("Marked for removal. Use secondaryAsset instead. Read-only mirror.")]
		public ushort secondaryItem;

		[Obsolete("Marked for removal. Use secondaryItemState instead. Read-only mirror.")]
		public byte[] secondaryState;

		public IItemState secondaryItemState { get; set; }

		public byte face;
		public byte hair;
		public byte beard;

		public Color skin;
		public Color color;
		public Color markerColor;
		public Color BeardColor
		{
			get;
			set;
		}

		public bool hand;

		public string name;
		public string nick;
		public CSteamID group;
		public EPlayerSkillset skillset;

		// if we haven't played yet us hero tier items
		public void applyHero()
		{
			shirt = 0;
			pants = 0;
			hat = 0;
			backpack = 0;
			vest = 0;
			mask = 0;
			glasses = 0;
			shirtAsset = null;
			pantsAsset = null;
			hatAsset = null;
			backpackAsset = null;
			vestAsset = null;
			maskAsset = null;
			glassesAsset = null;

			primaryItem = 0;
			primaryAsset = null;
			primaryState = new byte[0];
			primaryItemState = null;

			secondaryItem = 0;
			secondaryAsset = null;
			secondaryState = new byte[0];
			secondaryItemState = null;

			// TODO: Hero skillsets still use legacy IDs.
			for (int index = 0; index < PlayerInventory.SKILLSETS_HERO[(byte) skillset].Length; index++)
			{
				ushort id = PlayerInventory.SKILLSETS_HERO[(byte) skillset][index];
				ItemAsset asset = Assets.find(EAssetType.ITEM, id) as ItemAsset;

				if (asset != null)
				{
					switch (asset.type)
					{
						case EItemType.SHIRT:
							shirt = id;
							shirtAsset = asset as ItemShirtAsset;
							break;
						case EItemType.PANTS:
							pants = id;
							pantsAsset = asset as ItemPantsAsset;
							break;
						case EItemType.HAT:
							hat = id;
							hatAsset = asset as ItemHatAsset;	
							break;
						case EItemType.BACKPACK:
							backpack = id;
							backpackAsset = asset as ItemBackpackAsset;
							break;
						case EItemType.VEST:
							vest = id;
							vestAsset = asset as ItemVestAsset;
							break;
						case EItemType.MASK:
							mask = id;
							maskAsset = asset as ItemMaskAsset;
							break;
						case EItemType.GLASSES:
							glasses = id;
							glassesAsset = asset as ItemGlassesAsset;
							break;
						case EItemType.GUN:
						case EItemType.MELEE:
							if (asset.slot == ESlotType.PRIMARY)
							{
								primaryItem = id;
								primaryAsset = asset as ItemAsset;
								primaryItemState = asset.GetState(EItemOrigin.ADMIN);
								primaryState = primaryItemState?.ToLegacyState() ?? new byte[0];
							}
							else
							{
								secondaryItem = id;
								secondaryAsset = asset as ItemAsset;
								secondaryItemState = asset.GetState(EItemOrigin.ADMIN);
								secondaryState = secondaryItemState?.ToLegacyState() ?? new byte[0];
							}
							break;
					}
				}
			}
		}

		public Character()//bool newCloud)
		{
			face = (byte) Random.Range(0, Customization.FACES_FREE);
			hair = (byte) Random.Range(0, Customization.HAIRS_FREE);
			beard = 0;

			skin = Customization.SKINS[Random.Range(0, Customization.SKINS.Length)];
			color = Customization.COLORS[Random.Range(0, Customization.COLORS.Length)];
			markerColor = Customization.MARKER_COLORS[Random.Range(0, Customization.MARKER_COLORS.Length)];
			BeardColor = color;

			hand = false;

			name = Provider.clientName;
			nick = Provider.clientName;
			group = CSteamID.Nil;
			skillset = (EPlayerSkillset) Random.Range(1, Customization.SKILLSETS);

			applyHero();
		}

		private static IItemState CreateItemStateFromLegacy(ItemAsset asset, byte[] legacyState)
		{
			IItemState itemState = asset?.GetState();
			if (legacyState != null)
				itemState?.FromLegacyState(legacyState);
			return itemState;
		}

		[Obsolete("Marked for removal. Use the overload that takes ItemAsset parameters instead. Resolves assets immediately, could be problematic.")]
		public Character(ushort newShirt, ushort newPants, ushort newHat, ushort newBackpack, ushort newVest, ushort newMask, ushort newGlasses, ulong newPackageShirt, ulong newPackagePants, ulong newPackageHat, ulong newPackageBackpack, ulong newPackageVest, ulong newPackageMask, ulong newPackageGlasses, ushort newPrimaryItem, byte[] newPrimaryState, ushort newSecondaryItem, byte[] newSecondaryState, byte newFace, byte newHair, byte newBeard, Color newSkin, Color newColor, Color newMarkerColor, Color newBeardColor, bool newHand, string newName, string newNick, CSteamID newGroup, EPlayerSkillset newSkillset): this(Assets.find(EAssetType.ITEM, newShirt) as ItemShirtAsset, Assets.find(EAssetType.ITEM, newPants) as ItemPantsAsset, Assets.find(EAssetType.ITEM, newHat) as ItemHatAsset, Assets.find(EAssetType.ITEM, newBackpack) as ItemBackpackAsset, Assets.find(EAssetType.ITEM, newVest) as ItemVestAsset, Assets.find(EAssetType.ITEM, newMask) as ItemMaskAsset, Assets.find(EAssetType.ITEM, newGlasses) as ItemGlassesAsset,
				newPackageShirt, newPackagePants, newPackageHat, newPackageBackpack, newPackageVest, newPackageMask, newPackageGlasses,
				Assets.find(EAssetType.ITEM, newPrimaryItem) as ItemAsset, CreateItemStateFromLegacy(Assets.find(EAssetType.ITEM, newPrimaryItem) as ItemAsset, newPrimaryState),
				Assets.find(EAssetType.ITEM, newSecondaryItem) as ItemAsset, CreateItemStateFromLegacy(Assets.find(EAssetType.ITEM, newSecondaryItem) as ItemAsset, newSecondaryState),
				newFace, newHair, newBeard,
				newSkin, newColor, newMarkerColor, newBeardColor,
				newHand, newName, newNick, newGroup, newSkillset)//, bool newAnonymous)//, bool newCloud)
		{

		}

		public Character(ItemShirtAsset newShirt, ItemPantsAsset newPants, ItemHatAsset newHat, ItemBackpackAsset newBackpack, ItemVestAsset newVest, ItemMaskAsset newMask, ItemGlassesAsset newGlasses,
			ulong newPackageShirt, ulong newPackagePants, ulong newPackageHat, ulong newPackageBackpack, ulong newPackageVest, ulong newPackageMask, ulong newPackageGlasses,
			ItemAsset newPrimaryItem, IItemState newPrimaryState, ItemAsset newSecondaryItem, IItemState newSecondaryState,
			byte newFace, byte newHair, byte newBeard,
			Color newSkin, Color newColor, Color newMarkerColor, Color newBeardColor,
			bool newHand, string newName, string newNick, CSteamID newGroup, EPlayerSkillset newSkillset)
			: this(newShirt.ToReference(), newPants.ToReference(), newHat.ToReference(), newBackpack.ToReference(), newVest.ToReference(), newMask.ToReference(), newGlasses.ToReference(),
				newPackageShirt, newPackagePants, newPackageHat, newPackageBackpack, newPackageVest, newPackageMask, newPackageGlasses,
				newPrimaryItem.ToReference(), newPrimaryState, newSecondaryItem.ToReference(), newSecondaryState,
				newFace, newHair, newBeard,
				newSkin, newColor, newMarkerColor, newBeardColor,
				newHand, newName, newNick, newGroup, newSkillset)
		{
		}

		public Character(AssetReference<ItemShirtAsset> newShirt, AssetReference<ItemPantsAsset> newPants, AssetReference<ItemHatAsset> newHat, AssetReference<ItemBackpackAsset> newBackpack, AssetReference<ItemVestAsset> newVest, AssetReference<ItemMaskAsset> newMask, AssetReference<ItemGlassesAsset> newGlasses,
	ulong newPackageShirt, ulong newPackagePants, ulong newPackageHat, ulong newPackageBackpack, ulong newPackageVest, ulong newPackageMask, ulong newPackageGlasses,
	AssetReference<ItemAsset> newPrimaryItem, IItemState newPrimaryState, AssetReference<ItemAsset> newSecondaryItem, IItemState newSecondaryState,
	byte newFace, byte newHair, byte newBeard,
	Color newSkin, Color newColor, Color newMarkerColor, Color newBeardColor,
	bool newHand, string newName, string newNick, CSteamID newGroup, EPlayerSkillset newSkillset)
		{
			// The ref setters also update the legacy ID fields.
			shirtRef = newShirt;
			pantsRef = newPants;
			hatRef = newHat;
			backpackRef = newBackpack;
			vestRef = newVest;
			maskRef = newMask;
			glassesRef = newGlasses;

			packageShirt = newPackageShirt;
			packagePants = newPackagePants;
			packageHat = newPackageHat;
			packageBackpack = newPackageBackpack;
			packageVest = newPackageVest;
			packageMask = newPackageMask;
			packageGlasses = newPackageGlasses;

			primaryRef = newPrimaryItem;
			secondaryRef = newSecondaryItem;

			primaryItemState = newPrimaryState;
			primaryState = newPrimaryState?.ToLegacyState() ?? new byte[0];

			secondaryItemState = newSecondaryState;
			secondaryState = newSecondaryState?.ToLegacyState() ?? new byte[0];

			face = newFace;
			hair = newHair;
			beard = newBeard;

			skin = newSkin;
			color = newColor;
			markerColor = newMarkerColor;
			BeardColor = newBeardColor;

			hand = newHand;

			name = newName;
			nick = newNick;
			group = newGroup;
			skillset = newSkillset;
		}
	}
}
