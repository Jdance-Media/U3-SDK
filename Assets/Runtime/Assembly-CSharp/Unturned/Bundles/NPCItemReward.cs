////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using UnityEngine;

namespace SDG.Unturned
{
	public class NPCItemReward : INPCReward
	{
		public CachingBcAssetRef ItemAssetRef
		{
			get => _itemAssetRef;
		}
		private CachingBcAssetRef _itemAssetRef;

		public byte amount
		{
			get;
			protected set;
		}

		public bool shouldAutoEquip
		{
			get;
			protected set;
		}

		public int sight
		{
			get;
			protected set;
		}

		internal bool hasSightOverride;
		internal CachingBcAssetRef sightRef;

		public int tactical
		{
			get;
			protected set;
		}

		internal bool hasTacticalOverride;
		internal CachingBcAssetRef tacticalRef;

		public int grip
		{
			get;
			protected set;
		}

		internal bool hasGripOverride;
		internal CachingBcAssetRef gripRef;

		public int barrel
		{
			get;
			protected set;
		}

		internal bool hasBarrelOverride;
		internal CachingBcAssetRef barrelRef;

		public int magazine
		{
			get;
			protected set;
		}

		internal bool hasMagazineOverride;
		internal CachingBcAssetRef magazineRef;

		public int ammo
		{
			get;
			protected set;
		}

		public EItemOrigin origin
		{
			get;
			protected set;
		}

		public ItemAsset GetItemAsset()
		{
			return _itemAssetRef.Get<ItemAsset>();
		}

		public override void GrantReward(Player player)
		{
			ItemAsset asset = GetItemAsset();
			if (asset == null)
				return;

			// At one point there was a bug because the created Item was shared
			// between each iteration, rather than unique instances.
			for (byte number = 0; number < amount; number++)
			{
				Item item;
				if (hasSightOverride || hasTacticalOverride || hasGripOverride || hasBarrelOverride || hasMagazineOverride || ammo > -1)
				{
					ItemGunAsset gunAsset = asset as ItemGunAsset;
					if (gunAsset != null)
					{
						ItemSightAsset sightAsset = hasSightOverride ? sightRef.Get<ItemSightAsset>() : gunAsset.SelectDefaultSight();

						ItemTacticalAsset tacticalAsset = hasTacticalOverride ? tacticalRef.Get<ItemTacticalAsset>() : gunAsset.SelectDefaultTactical();

						ItemGripAsset gripAsset = hasGripOverride ? gripRef.Get<ItemGripAsset>() : gunAsset.SelectDefaultGrip();

						ItemBarrelAsset barrelAsset = hasBarrelOverride ? barrelRef.Get<ItemBarrelAsset>() : gunAsset.SelectDefaultBarrel();

						ItemMagazineAsset magazineAsset = hasMagazineOverride ? magazineRef.Get<ItemMagazineAsset>() : gunAsset.SelectDefaultMagazine();

						byte spawnAmmo = ammo > -1 ? MathfEx.ClampToByte(ammo) : gunAsset.ammoMax;
						GunState state = gunAsset.GetState(sightAsset, tacticalAsset, gripAsset, barrelAsset, magazineAsset, spawnAmmo);
						item = new Item(asset, 1, 100, state);
					}
					else
					{
						// Gun properties were specified for non-gun item, but this may have happened if
						// the asset was created in third-party tools which were setting them to zero
						// for all item rewards regardless. (public issue #3898)
						item = new Item(asset, origin);
					}
				}
				else
				{
					item = new Item(asset, origin);
				}

				player.inventory.forceAddItem(item, shouldAutoEquip, false);
			}
		}

		public override string formatReward(Player player)
		{
			if (string.IsNullOrEmpty(text))
			{
				text = PlayerNPCQuestUI.localization.FormatOrEmpty("Reward_Item");
			}

			string format;

			ItemAsset asset = GetItemAsset();
			if (asset != null)
			{
				format = "<color=" + Palette.hex(ItemTool.getRarityColorUI(asset.rarity)) + ">" + asset.itemName + "</color>";
			}
			else
			{
				format = "?";
			}

			return Local.FormatText(text, amount, format);
		}

		public override ISleekElement createUI(Player player)
		{
			string text = formatReward(player);

			if (string.IsNullOrEmpty(text))
			{
				return null;
			}

			ItemAsset itemAsset = GetItemAsset();
			if (itemAsset == null)
			{
				return null;
			}

			ISleekBox rewardBox = Glazier.Get().CreateBox();

			if (itemAsset.size_y == 1)
			{
				rewardBox.SizeOffset_Y = (itemAsset.size_y * 50) + 10;
			}
			else
			{
				rewardBox.SizeOffset_Y = (itemAsset.size_y * 25) + 10;
			}

			rewardBox.SizeScale_X = 1;

			SleekItemIcon itemImage = new SleekItemIcon();
			itemImage.PositionOffset_X = 5;
			itemImage.PositionOffset_Y = 5;

			if (itemAsset.size_y == 1)
			{
				itemImage.SizeOffset_X = itemAsset.size_x * 50;
				itemImage.SizeOffset_Y = itemAsset.size_y * 50;
			}
			else
			{
				itemImage.SizeOffset_X = itemAsset.size_x * 25;
				itemImage.SizeOffset_Y = itemAsset.size_y * 25;
			}

			rewardBox.AddChild(itemImage);

			itemImage.Refresh(itemAsset, 100, itemAsset.GetState(false), Mathf.RoundToInt(itemImage.SizeOffset_X), Mathf.RoundToInt(itemImage.SizeOffset_Y));

			ISleekLabel rewardLabel = Glazier.Get().CreateLabel();
			rewardLabel.PositionOffset_X = 10 + itemImage.SizeOffset_X;
			rewardLabel.SizeOffset_X = -15 - itemImage.SizeOffset_X;
			rewardLabel.SizeScale_X = 1;
			rewardLabel.SizeScale_Y = 1;
			rewardLabel.TextAlignment = TextAnchor.MiddleLeft;
			rewardLabel.TextColor = ESleekTint.RICH_TEXT_DEFAULT;
			rewardLabel.TextContrastContext = ETextContrastContext.InconspicuousBackdrop;
			rewardLabel.AllowRichText = true;
			rewardLabel.Text = text;
			rewardBox.AddChild(rewardLabel);

			return rewardBox;
		}

		internal override void PopulateV2(in PopulateRewardParameters p)
		{
			base.PopulateV2(p);

			if (!p.data.TryParseBcAssetRef("ID", EAssetType.ITEM, out _itemAssetRef))
			{
				p.ReportRequiredOptionInvalid("ID");
			}

			if (p.data.TryParseUInt8("Amount", out byte _amount))
			{
				amount = _amount;
			}
			else
			{
				p.ReportRequiredOptionInvalid("Amount");
			}

			shouldAutoEquip = p.data.ParseBool("Auto_Equip");
			origin = p.data.ParseEnum("Origin", EItemOrigin.CRAFT);

			sight = p.data.ParseInt32("Sight", defaultValue: -1);
			sightRef = p.data.ParseGuidOrLegacyIdV2("Sight", EAssetType.ITEM);
			hasSightOverride = sight > -1 || sightRef.IsAssigned;

			tactical = p.data.ParseInt32("Tactical", defaultValue: -1);
			tacticalRef = p.data.ParseGuidOrLegacyIdV2("Tactical", EAssetType.ITEM);
			hasTacticalOverride = tactical > -1 || tacticalRef.IsAssigned;

			grip = p.data.ParseInt32("Grip", defaultValue: -1);
			gripRef = p.data.ParseGuidOrLegacyIdV2("Grip", EAssetType.ITEM);
			hasGripOverride = grip > -1 || gripRef.IsAssigned;

			barrel = p.data.ParseInt32("Barrel", defaultValue: -1);
			barrelRef = p.data.ParseGuidOrLegacyIdV2("Barrel", EAssetType.ITEM);
			hasBarrelOverride = barrel > -1 || barrelRef.IsAssigned;

			magazine = p.data.ParseInt32("Magazine", defaultValue: -1);
			magazineRef = p.data.ParseGuidOrLegacyIdV2("Magazine", EAssetType.ITEM);
			hasMagazineOverride = magazine > -1 || magazineRef.IsAssigned;

			ammo = p.data.ParseInt32("Ammo", defaultValue: -1);
		}

		internal override void PopulateLegacy(in PopulateRewardParameters p)
		{
			base.PopulateLegacy(p);

			if (!p.data.TryParseBcAssetRef(p.legacyPrefix + "_ID", EAssetType.ITEM, out _itemAssetRef))
			{
				p.ReportRequiredOptionInvalid("ID");
			}

			if (p.data.TryParseUInt8(p.legacyPrefix + "_Amount", out byte _amount))
			{
				amount = _amount;
			}
			else
			{
				p.ReportRequiredOptionInvalid("Amount");
			}

			shouldAutoEquip = p.data.ParseBool(p.legacyPrefix + "_Auto_Equip");
			origin = p.data.ParseEnum(p.legacyPrefix + "_Origin", EItemOrigin.CRAFT);

			sight = p.data.ParseInt32(p.legacyPrefix + "_Sight", defaultValue: -1);
			sightRef = p.data.ParseGuidOrLegacyIdV2(p.legacyPrefix + "_Sight", EAssetType.ITEM);
			hasSightOverride = sight > -1 || sightRef.IsAssigned;

			tactical = p.data.ParseInt32(p.legacyPrefix + "_Tactical", defaultValue: -1);
			tacticalRef = p.data.ParseGuidOrLegacyIdV2(p.legacyPrefix + "_Tactical", EAssetType.ITEM);
			hasTacticalOverride = tactical > -1 || tacticalRef.IsAssigned;

			grip = p.data.ParseInt32(p.legacyPrefix + "_Grip", defaultValue: -1);
			gripRef = p.data.ParseGuidOrLegacyIdV2(p.legacyPrefix + "_Grip", EAssetType.ITEM);
			hasGripOverride = grip > -1 || gripRef.IsAssigned;

			barrel = p.data.ParseInt32(p.legacyPrefix + "_Barrel", defaultValue: -1);
			barrelRef = p.data.ParseGuidOrLegacyIdV2(p.legacyPrefix + "_Barrel", EAssetType.ITEM);
			hasBarrelOverride = barrel > -1 || barrelRef.IsAssigned;

			magazine = p.data.ParseInt32(p.legacyPrefix + "_Magazine", defaultValue: -1);
			magazineRef = p.data.ParseGuidOrLegacyIdV2(p.legacyPrefix + "_Magazine", EAssetType.ITEM);
			hasMagazineOverride = magazine > -1 || magazineRef.IsAssigned;

			ammo = p.data.ParseInt32(p.legacyPrefix + "_Ammo", defaultValue: -1);
		}

		public NPCItemReward() { }

		[System.Obsolete]
		public NPCItemReward(System.Guid newItemGuid, ushort newID, byte newAmount, bool newShouldAutoEquip, int newSight, int newTactical, int newGrip, int newBarrel, int newMagazine, int newAmmo, EItemOrigin origin, string newText) : base(newText)
		{
			_itemAssetRef = new CachingBcAssetRef(newItemGuid, EAssetType.ITEM, newID);
			amount = newAmount;
			shouldAutoEquip = newShouldAutoEquip;

			sight = newSight;
			sightRef = newSight > 0 ? new CachingBcAssetRef(EAssetType.ITEM, MathfEx.ClampToUShort(newSight)) : CachingBcAssetRef.Empty;
			hasSightOverride = newSight > -1;

			tactical = newTactical;
			tacticalRef = newTactical > 0 ? new CachingBcAssetRef(EAssetType.ITEM, MathfEx.ClampToUShort(newTactical)) : CachingBcAssetRef.Empty;
			hasTacticalOverride = newTactical > -1;

			grip = newGrip;
			gripRef = newGrip > 0 ? new CachingBcAssetRef(EAssetType.ITEM, MathfEx.ClampToUShort(newGrip)) : CachingBcAssetRef.Empty;
			hasGripOverride = newGrip > -1;

			barrel = newBarrel;
			barrelRef = newBarrel > 0 ? new CachingBcAssetRef(EAssetType.ITEM, MathfEx.ClampToUShort(newBarrel)) : CachingBcAssetRef.Empty;
			hasBarrelOverride = newBarrel > -1;

			magazine = newMagazine;
			magazineRef = newMagazine > 0 ? new CachingBcAssetRef(EAssetType.ITEM, MathfEx.ClampToUShort(newMagazine)) : CachingBcAssetRef.Empty;
			hasMagazineOverride = newMagazine > -1;

			ammo = newAmmo;
			this.origin = origin;
		}

		[System.Obsolete]
		public System.Guid itemGuid => ItemAssetRef.Guid;

		[System.Obsolete]
		public ushort id => ItemAssetRef.LegacyId;
	}
}
