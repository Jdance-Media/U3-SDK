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
		[Obsolete("Marked for removal. Use shirtAsset instead.")]
		public ushort shirt;

		[Obsolete("Marked for removal. Use pantsAsset instead.")]
		public ushort pants;

		[Obsolete("Marked for removal. Use hatAsset instead.")]
		public ushort hat;

		[Obsolete("Marked for removal. Use backpackAsset instead.")]
		public ushort backpack;

		[Obsolete("Marked for removal. Use vestAsset instead.")]
		public ushort vest;

		[Obsolete("Marked for removal. Use maskAsset instead.")]
		public ushort mask;

		[Obsolete("Marked for removal. Use glassesAsset instead.")]
		public ushort glasses;

		private ItemShirtAsset _shirtAsset;
		private ItemPantsAsset _pantsAsset;
		private ItemHatAsset _hatAsset;
		private ItemBackpackAsset _backpackAsset;
		private ItemVestAsset _vestAsset;
		private ItemMaskAsset _maskAsset;
		private ItemGlassesAsset _glassesAsset;

		public ItemShirtAsset shirtAsset
		{
			get
			{
				_shirtAsset ??= Assets.find(EAssetType.ITEM, shirt) as ItemShirtAsset;
				shirt = _shirtAsset?.id ?? 0;
				return _shirtAsset;
			}
			set => _shirtAsset = value;
		}

		public ItemPantsAsset pantsAsset
		{
			get
			{
				_pantsAsset ??= Assets.find(EAssetType.ITEM, pants) as ItemPantsAsset;
				pants = _pantsAsset?.id ?? 0;
				return _pantsAsset;
			}
			set => _pantsAsset = value;
		}

		public ItemHatAsset hatAsset
		{
			get
			{
				_hatAsset ??= Assets.find(EAssetType.ITEM, hat) as ItemHatAsset;
				hat = _hatAsset?.id ?? 0;
				return _hatAsset;
			}
			set => _hatAsset = value;
		}

		public ItemBackpackAsset backpackAsset
		{
			get
			{
				_backpackAsset ??= Assets.find(EAssetType.ITEM, backpack) as ItemBackpackAsset;
				backpack = _backpackAsset?.id ?? 0;
				return _backpackAsset;
			}
			set => _backpackAsset = value;
		}

		public ItemVestAsset vestAsset
		{
			get
			{
				_vestAsset ??= Assets.find(EAssetType.ITEM, vest) as ItemVestAsset;
				vest = _vestAsset?.id ?? 0;
				return _vestAsset;
			}
			set => _vestAsset = value;
		}

		public ItemMaskAsset maskAsset
		{
			get
			{
				_maskAsset ??= Assets.find(EAssetType.ITEM, mask) as ItemMaskAsset;
				mask = _maskAsset?.id ?? 0;
				return _maskAsset;
			}
			set => _maskAsset = value;
		}

		public ItemGlassesAsset glassesAsset
		{
			get
			{
				_glassesAsset ??= Assets.find(EAssetType.ITEM, glasses) as ItemGlassesAsset;
				glasses = _glassesAsset?.id ?? 0;
				return _glassesAsset;
			}
			set => _glassesAsset = value;
		}

		public ulong packageShirt;
		public ulong packagePants;
		public ulong packageHat;
		public ulong packageBackpack;
		public ulong packageVest;
		public ulong packageMask;
		public ulong packageGlasses;

		private ItemAsset _primaryAsset;

		public ItemAsset primaryAsset
		{
			get
			{
				_primaryAsset ??= Assets.find(EAssetType.ITEM, primaryItem) as ItemAsset;
				primaryItem = _primaryAsset?.id ?? 0;
				return _primaryAsset;
			}
			internal set => _primaryAsset = value;
		}
		[Obsolete("Marked for removal. Use primaryAsset instead.")]
		public ushort primaryItem;
		public byte[] primaryState;


		private ItemAsset _secondaryAsset;

		public ItemAsset secondaryAsset
		{
			get
			{
				_secondaryAsset ??= Assets.find(EAssetType.ITEM, secondaryItem) as ItemAsset;
				secondaryItem = _secondaryAsset?.id ?? 0;
				return _secondaryAsset;
			}
			internal set => _secondaryAsset = value;
		}
		[Obsolete("Marked for removal. Use secondaryAsset instead.")]
		public ushort secondaryItem;
		public byte[] secondaryState;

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

			secondaryItem = 0;
			secondaryAsset = null;
			secondaryState = new byte[0];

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
								primaryState = asset.getState(EItemOrigin.ADMIN);
							}
							else
							{
								secondaryItem = id;
								secondaryAsset = asset as ItemAsset;
								secondaryState = asset.getState(EItemOrigin.ADMIN);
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

		[Obsolete("Marked for removal. Use the overload that takes ItemAsset parameters instead.")]
		public Character(ushort newShirt, ushort newPants, ushort newHat, ushort newBackpack, ushort newVest, ushort newMask, ushort newGlasses, ulong newPackageShirt, ulong newPackagePants, ulong newPackageHat, ulong newPackageBackpack, ulong newPackageVest, ulong newPackageMask, ulong newPackageGlasses, ushort newPrimaryItem, byte[] newPrimaryState, ushort newSecondaryItem, byte[] newSecondaryState, byte newFace, byte newHair, byte newBeard, Color newSkin, Color newColor, Color newMarkerColor, Color newBeardColor, bool newHand, string newName, string newNick, CSteamID newGroup, EPlayerSkillset newSkillset): this(Assets.find(EAssetType.ITEM, newShirt) as ItemShirtAsset, Assets.find(EAssetType.ITEM, newPants) as ItemPantsAsset, Assets.find(EAssetType.ITEM, newHat) as ItemHatAsset, Assets.find(EAssetType.ITEM, newBackpack) as ItemBackpackAsset, Assets.find(EAssetType.ITEM, newVest) as ItemVestAsset, Assets.find(EAssetType.ITEM, newMask) as ItemMaskAsset, Assets.find(EAssetType.ITEM, newGlasses) as ItemGlassesAsset,
				newPackageShirt, newPackagePants, newPackageHat, newPackageBackpack, newPackageVest, newPackageMask, newPackageGlasses,
				Assets.find(EAssetType.ITEM, newPrimaryItem) as ItemAsset, newPrimaryState,
				Assets.find(EAssetType.ITEM, newSecondaryItem) as ItemAsset, newSecondaryState,
				newFace, newHair, newBeard,
				newSkin, newColor, newMarkerColor, newBeardColor,
				newHand, newName, newNick, newGroup, newSkillset)//, bool newAnonymous)//, bool newCloud)
		{

		}

		public Character(ItemShirtAsset newShirt, ItemPantsAsset newPants, ItemHatAsset newHat, ItemBackpackAsset newBackpack, ItemVestAsset newVest, ItemMaskAsset newMask, ItemGlassesAsset newGlasses,
			ulong newPackageShirt, ulong newPackagePants, ulong newPackageHat, ulong newPackageBackpack, ulong newPackageVest, ulong newPackageMask, ulong newPackageGlasses,
			ItemAsset newPrimaryItem, byte[] newPrimaryState, ItemAsset newSecondaryItem, byte[] newSecondaryState,
			byte newFace, byte newHair, byte newBeard,
			Color newSkin, Color newColor, Color newMarkerColor, Color newBeardColor,
			bool newHand, string newName, string newNick, CSteamID newGroup, EPlayerSkillset newSkillset)//, bool newAnonymous)//, bool newCloud)
		{
			shirt = newShirt?.id ?? 0;
			pants = newPants?.id ?? 0;
			hat = newHat?.id ?? 0;
			backpack = newBackpack?.id ?? 0;
			vest = newVest?.id ?? 0;
			mask = newMask?.id ?? 0;
			glasses = newGlasses?.id ?? 0;
			shirtAsset = newShirt;
			pantsAsset = newPants;
			hatAsset = newHat;
			backpackAsset = newBackpack;
			vestAsset = newVest;
			maskAsset = newMask;
			glassesAsset = newGlasses;

			packageShirt = newPackageShirt;
			packagePants = newPackagePants;
			packageHat = newPackageHat;
			packageBackpack = newPackageBackpack;
			packageVest = newPackageVest;
			packageMask = newPackageMask;
			packageGlasses = newPackageGlasses;

			primaryItem = newPrimaryItem?.id ?? 0;
			secondaryItem = newSecondaryItem?.id ?? 0;
			primaryAsset = newPrimaryItem;
			secondaryAsset = newSecondaryItem;

			primaryState = newPrimaryState;
			secondaryState = newSecondaryState;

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
