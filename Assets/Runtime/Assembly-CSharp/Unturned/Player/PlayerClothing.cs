////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using SDG.NetTransport;
using Steamworks;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace SDG.Unturned
{
	public delegate void ShirtUpdated(ushort newShirt, byte newShirtQuality, byte[] newShirtState);
	public delegate void PantsUpdated(ushort newPants, byte newPantsQuality, byte[] newPantsState);
	public delegate void HatUpdated(ushort newHat, byte newHatQuality, byte[] newHatState);
	public delegate void BackpackUpdated(ushort newBackpack, byte newBackpackQuality, byte[] newBackpackState);
	public delegate void VestUpdated(ushort newVest, byte newVestQuality, byte[] newVestState);
	public delegate void MaskUpdated(ushort newMask, byte newMaskQuality, byte[] newMaskState);
	public delegate void GlassesUpdated(ushort newGlasses, byte newGlassesQuality, byte[] newGlassesState);

	public delegate void ClothingUpdated(ref ClothingUpdatedParameters p);

	public struct ClothingUpdatedParameters
	{
		public readonly EClothingType clothingType;
		public readonly ItemClothingAsset clothingAsset;
		public readonly byte clothingQuality;

		[Obsolete("Marked for removal. Plugins should avoid using states.")]
		public readonly byte[] clothingState;

		public readonly IItemState clothingItemState;

		[Obsolete("Marked for removal. Use version that takes IItemState.")]
		public ClothingUpdatedParameters(EClothingType clothingType, ItemClothingAsset clothingAsset, byte clothingQuality, byte[] clothingState)
		{
			this.clothingType = clothingType;
			this.clothingAsset = clothingAsset;
			this.clothingQuality = clothingQuality;
			this.clothingState = clothingState;
			IItemState itemState = clothingAsset?.GetState();
			if (clothingState != null)
				itemState?.FromLegacyState(clothingState);
			this.clothingItemState = itemState;
		}

		public ClothingUpdatedParameters(EClothingType clothingType, ItemClothingAsset clothingAsset, byte clothingQuality, IItemState clothingState)
		{
			this.clothingType = clothingType;
			this.clothingAsset = clothingAsset;
			this.clothingQuality = clothingQuality;
			this.clothingItemState = clothingState;
			this.clothingState = clothingState?.ToLegacyState() ?? new byte[0];
		}
	}
	public delegate void VisualToggleChanged(PlayerClothing sender);

	public enum EClothingType
	{
		SHIRT,
		PANTS,
		HAT,
		BACKPACK,
		VEST,
		MASK,
		GLASSES
	}

	[NetEnum]
	public enum EVisualToggleType
	{
		COSMETIC,
		SKIN,
		MYTHIC
	}

	public class PlayerClothing : PlayerCaller
	{
		private const byte SAVEDATA_VERSION_REPLACED_ITEM_STATES = 8;
		private const byte SAVEDATA_VERSION_NEWEST = SAVEDATA_VERSION_REPLACED_ITEM_STATES;
		public static readonly byte SAVEDATA_VERSION = SAVEDATA_VERSION_NEWEST;


		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public ShirtUpdated onShirtUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public PantsUpdated onPantsUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public HatUpdated onHatUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public BackpackUpdated onBackpackUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public VestUpdated onVestUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public MaskUpdated onMaskUpdated;
		[Obsolete("Marked for removal. Use OnClothingUpdated or global version.")]
		public GlassesUpdated onGlassesUpdated;

		public event ClothingUpdated OnClothingUpdated;

		/// <summary>
		/// Called when the player clicks the cosmetic, visual or skin toggle buttons.
		/// </summary>
		public event VisualToggleChanged VisualToggleChanged;

		/// <summary>
		/// Invoked after any player's shirt values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnShirtChanged_Global;
		/// <summary>
		/// Invoked after any player's shirt values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnPantsChanged_Global;
		/// <summary>
		/// Invoked after any player's hat values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnHatChanged_Global;
		/// <summary>
		/// Invoked after any player's backpack values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnBackpackChanged_Global;
		/// <summary>
		/// Invoked after any player's backpack values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnVestChanged_Global;
		/// <summary>
		/// Invoked after any player's backpack values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnMaskChanged_Global;
		/// <summary>
		/// Invoked after any player's glasses values change (not including loading).
		/// </summary>
		public static event System.Action<PlayerClothing> OnGlassesChanged_Global;

		public HumanClothes firstClothes
		{
			get;
			private set;
		}

		public HumanClothes thirdClothes
		{
			get;
			private set;
		}

		public HumanClothes characterClothes
		{
			get;
			private set;
		}

		public bool isVisual => thirdClothes.isVisual;
		public bool isSkinned
		{
			get;
			private set;
		}
		public bool isMythic => thirdClothes.isMythic;

		public ItemShirtAsset shirtAsset => thirdClothes.shirtAsset;

		public ItemPantsAsset pantsAsset => thirdClothes.pantsAsset;

		public ItemHatAsset hatAsset => thirdClothes.hatAsset;

		public ItemBackpackAsset backpackAsset => thirdClothes.backpackAsset;

		public ItemVestAsset vestAsset => thirdClothes.vestAsset;

		public ItemMaskAsset maskAsset => thirdClothes.maskAsset;

		public ItemGlassesAsset glassesAsset => thirdClothes.glassesAsset;

		public byte shirtQuality;
		public byte pantsQuality;
		public byte hatQuality;
		public byte backpackQuality;
		public byte vestQuality;
		public byte maskQuality;
		public byte glassesQuality;

		[Obsolete("Marked for removal. Use shirtItemState. Read-only mirror.")]
		public byte[] shirtState;
		public IItemState shirtItemState { get; set; }
		[Obsolete("Marked for removal. Use pantsItemState. Read-only mirror.")]
		public byte[] pantsState;
		public IItemState pantsItemState { get; set; }
		[Obsolete("Marked for removal. Use hatItemState. Read-only mirror.")]
		public byte[] hatState;
		public IItemState hatItemState { get; set; }
		[Obsolete("Marked for removal. Use backpackItemState. Read-only mirror.")]
		public byte[] backpackState;
		public IItemState backpackItemState { get; set; }
		[Obsolete("Marked for removal. Use vestItemState. Read-only mirror.")]
		public byte[] vestState;
		public IItemState vestItemState { get; set; }
		[Obsolete("Marked for removal. Use maskItemState. Read-only mirror.")]
		public byte[] maskState;
		public IItemState maskItemState { get; set; }
		[Obsolete("Marked for removal. Use glassesItemState. Read-only mirror.")]
		public byte[] glassesState;
		public IItemState glassesItemState { get; set; }

		public int visualShirt => thirdClothes.visualShirt;

		public int visualPants => thirdClothes.visualPants;

		public int visualHat => thirdClothes.visualHat;

		public int visualBackpack => thirdClothes.visualBackpack;

		public int visualVest => thirdClothes.visualVest;

		public int visualMask => thirdClothes.visualMask;

		public int visualGlasses => thirdClothes.visualGlasses;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort shirt => thirdClothes.shirt;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort pants => thirdClothes.pants;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort hat => thirdClothes.hat;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort backpack => thirdClothes.backpack;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort vest => thirdClothes.vest;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort mask => thirdClothes.mask;

		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort glasses => thirdClothes.glasses;

		public byte face => thirdClothes.face;

		public byte hair => thirdClothes.hair;

		public byte beard => thirdClothes.beard;

		public Color skin => thirdClothes.skin;

		public Color color => thirdClothes.color;
		public Color BeardColor => thirdClothes.BeardColor;

		[System.Obsolete]
		public void tellUpdateShirtQuality(CSteamID steamID, byte quality)
		{
			ReceiveShirtQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendShirtQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveShirtQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateShirtQuality))]
		public void ReceiveShirtQuality(byte quality)
		{
			shirtQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.SHIRT, shirtAsset, shirtQuality, shirtItemState);
			OnClothingUpdated?.Invoke(ref p);
			onShirtUpdated?.Invoke(shirtAsset?.id ?? 0, shirtQuality, shirtItemState?.ToLegacyState() ?? new byte[0]);
		}

		public void sendUpdateShirtQuality()
		{
			SendShirtQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), shirtQuality);
		}

		[System.Obsolete]
		public void tellUpdatePantsQuality(CSteamID steamID, byte quality)
		{
			ReceivePantsQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendPantsQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceivePantsQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdatePantsQuality))]
		public void ReceivePantsQuality(byte quality)
		{
			pantsQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.PANTS, pantsAsset, pantsQuality, pantsItemState);
			OnClothingUpdated?.Invoke(ref p);
			onPantsUpdated?.Invoke(pantsAsset?.id ?? 0, pantsQuality, pantsItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdatePantsQuality()
		{
			SendPantsQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), pantsQuality);
		}

		[System.Obsolete]
		public void tellUpdateHatQuality(CSteamID steamID, byte quality)
		{
			ReceiveHatQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendHatQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveHatQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateHatQuality))]
		public void ReceiveHatQuality(byte quality)
		{
			hatQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.HAT, hatAsset, hatQuality, hatItemState);
			OnClothingUpdated?.Invoke(ref p);
			onHatUpdated?.Invoke(hatAsset?.id ?? 0, hatQuality, hatItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdateHatQuality()
		{
			SendHatQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), hatQuality);
		}

		[System.Obsolete]
		public void tellUpdateBackpackQuality(CSteamID steamID, byte quality)
		{
			ReceiveBackpackQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendBackpackQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveBackpackQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateBackpackQuality))]
		public void ReceiveBackpackQuality(byte quality)
		{
			backpackQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.BACKPACK, backpackAsset, backpackQuality, backpackItemState);
			OnClothingUpdated?.Invoke(ref p);
			onBackpackUpdated?.Invoke(backpackAsset?.id ?? 0, backpackQuality, backpackItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdateBackpackQuality()
		{
			SendBackpackQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), backpackQuality);
		}

		[System.Obsolete]
		public void tellUpdateVestQuality(CSteamID steamID, byte quality)
		{
			ReceiveVestQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendVestQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveVestQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateVestQuality))]
		public void ReceiveVestQuality(byte quality)
		{
			vestQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.VEST, vestAsset, vestQuality, vestItemState);
			OnClothingUpdated?.Invoke(ref p);
			onVestUpdated?.Invoke(vestAsset?.id ?? 0, vestQuality, vestItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdateVestQuality()
		{
			SendVestQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), vestQuality);
		}

		[System.Obsolete]
		public void tellUpdateMaskQuality(CSteamID steamID, byte quality)
		{
			ReceiveMaskQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendMaskQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveMaskQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateMaskQuality))]
		public void ReceiveMaskQuality(byte quality)
		{
			maskQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.MASK, maskAsset, maskQuality, maskItemState);
			OnClothingUpdated?.Invoke(ref p);
			onMaskUpdated?.Invoke(maskAsset?.id ?? 0, maskQuality, maskItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdateMaskQuality()
		{
			SendMaskQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), maskQuality);
		}

		public void updateMaskQuality()
		{
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.MASK, maskAsset, maskQuality, maskItemState);
			OnClothingUpdated?.Invoke(ref p);
			onMaskUpdated?.Invoke(maskAsset?.id ?? 0, maskQuality, maskItemState?.ToLegacyState() ?? new byte[0]);

		}

		[System.Obsolete]
		public void tellUpdateGlassesQuality(CSteamID steamID, byte quality)
		{
			ReceiveGlassesQuality(quality);
		}

		private static readonly ClientInstanceMethod<byte> SendGlassesQuality = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveGlassesQuality));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellUpdateGlassesQuality))]
		public void ReceiveGlassesQuality(byte quality)
		{
			glassesQuality = quality;
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.GLASSES, glassesAsset, glassesQuality, glassesItemState);
			OnClothingUpdated?.Invoke(ref p);
			onGlassesUpdated?.Invoke(glassesAsset?.id ?? 0, glassesQuality, glassesItemState?.ToLegacyState() ?? new byte[0]);

		}

		public void sendUpdateGlassesQuality()
		{
			SendGlassesQuality.Invoke(GetNetId(), ENetReliability.Reliable, channel.GetOwnerTransportConnection(), glassesQuality);
		}

		[System.Obsolete]
		public void tellWearShirt(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearShirt(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearShirtV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearShirt = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearShirt));

		[Obsolete("Marked for removal. Use ReceiveWearShirtV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearShirt))]
		public void ReceiveWearShirt(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemShirtAsset shirtAsset = Assets.find<ItemShirtAsset>(id);
			IItemState itemState = shirtAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearShirtV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearShirtV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearShirtV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearShirtV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.shirtGuid = id;
			shirtQuality = quality;
			shirtState = state?.ToLegacyState() ?? new byte[0];
			shirtItemState = state;
			thirdClothes.apply();

			if (firstClothes != null)
			{
				firstClothes.shirtGuid = id;
				firstClothes.apply();
			}

			if (characterClothes != null)
			{
				characterClothes.shirtGuid = id;
				characterClothes.apply();

				Characters.active.shirtRef = new AssetReference<ItemShirtAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.SHIRT, shirtAsset, shirtQuality, shirtItemState);
			OnClothingUpdated?.Invoke(ref p);
			onShirtUpdated?.Invoke(shirtAsset?.id ?? 0, quality, shirtItemState?.ToLegacyState() ?? new byte[0]);


			OnShirtChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.shirtAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.shirtAsset != null)
			{
				player.PlayAudioReference(thirdClothes.shirtAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapShirt(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapShirtRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapShirtRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapShirtRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapShirt))]
		public void ReceiveSwapShirtRequest(byte page, byte x, byte y)
		{
			if (player.equipment.checkSelection(PlayerInventory.SHIRT))
			{
				if (player.equipment.isBusy)
				{
					return;
				}

				player.equipment.dequip();
			}

			if (page == 255)
			{
				if (shirtAsset == null)
				{
					return;
				}

				AskWearShirt(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.SHIRT)
				{
					player.inventory.removeItem(page, index);

					AskWearShirt(jar.item.GetAsset<ItemShirtAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearShirt(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemShirtAsset asset = Assets.find(EAssetType.ITEM, id) as ItemShirtAsset;
			askWearShirt(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearShirt.")]
		public void askWearShirt(ItemShirtAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearShirt(asset, quality, itemState, playEffect);
		}

		public void AskWearShirt(ItemShirtAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemAsset currentAsset = shirtAsset;
			byte currentQuality = shirtQuality;
			IItemState currentState = shirtItemState;

			SendWearShirtV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapShirt(byte page, byte x, byte y)
		{
			if (page == 255 && shirtAsset == null)
			{
				// Client wants to remove shirt, but we are already not wearing shirt.
				return;
			}

			SendSwapShirtRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete]
		public void tellWearPants(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearPants(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearPantsV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearPants = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearPants));

		[Obsolete("Marked for removal. Use ReceiveWearPantsV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearPants))]
		public void ReceiveWearPants(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemPantsAsset pantsAsset = Assets.find<ItemPantsAsset>(id);
			IItemState itemState = pantsAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearPantsV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearPantsV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearPantsV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearPantsV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.pantsGuid = id;
			pantsQuality = quality;
			pantsState = state?.ToLegacyState() ?? new byte[0];
			pantsItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.pantsGuid = id;
				characterClothes.apply();

				Characters.active.pantsRef = new AssetReference<ItemPantsAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.PANTS, pantsAsset, pantsQuality, pantsItemState);
			OnClothingUpdated?.Invoke(ref p);
			onPantsUpdated?.Invoke(pantsAsset?.id ?? 0, quality, pantsItemState?.ToLegacyState() ?? new byte[0]);


			OnPantsChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.pantsAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.pantsAsset != null)
			{
				player.PlayAudioReference(thirdClothes.pantsAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapPants(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapPantsRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapPantsRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapPantsRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapPants))]
		public void ReceiveSwapPantsRequest(byte page, byte x, byte y)
		{
			if (player.equipment.checkSelection(PlayerInventory.PANTS))
			{
				if (player.equipment.isBusy)
				{
					return;
				}

				player.equipment.dequip();
			}

			if (page == 255)
			{
				if (pantsAsset == null)
				{
					return;
				}

				AskWearPants(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.PANTS)
				{
					player.inventory.removeItem(page, index);

					AskWearPants(jar.item.GetAsset<ItemPantsAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearPants(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemPantsAsset asset = Assets.find(EAssetType.ITEM, id) as ItemPantsAsset;
			askWearPants(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearPants.")]
		public void askWearPants(ItemPantsAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearPants(asset, quality, itemState, playEffect);
		}

		public void AskWearPants(ItemPantsAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemPantsAsset currentAsset = pantsAsset;
			byte currentQuality = pantsQuality;
			IItemState currentState = pantsItemState;

			SendWearPantsV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapPants(byte page, byte x, byte y)
		{
			if (page == 255 && pantsAsset == null)
			{
				// Client wants to remove pants, but we are already not wearing pants.
				return;
			}

			SendSwapPantsRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete]
		public void tellWearHat(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearHat(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearHatV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearHat = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearHat));

		[Obsolete("Marked for removal. Use ReceiveWearHatV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearHat))]
		public void ReceiveWearHat(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemHatAsset hatAsset = Assets.find<ItemHatAsset>(id);
			IItemState itemState = hatAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearHatV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearHatV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearHatV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearHatV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.hatGuid = id;
			hatQuality = quality;
			hatState = state?.ToLegacyState() ?? new byte[0];
			hatItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.hatGuid = id;
				characterClothes.apply();

				Characters.active.hatRef = new AssetReference<ItemHatAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.HAT, hatAsset, hatQuality, hatItemState);
			OnClothingUpdated?.Invoke(ref p);
			onHatUpdated?.Invoke(hatAsset?.id ?? 0, quality, hatItemState?.ToLegacyState() ?? new byte[0]);


			OnHatChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.hatAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.hatAsset != null)
			{
				player.PlayAudioReference(thirdClothes.hatAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapHat(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapHatRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapHatRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapHatRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapHat))]
		public void ReceiveSwapHatRequest(byte page, byte x, byte y)
		{
			if (page == 255)
			{
				if (hatAsset == null)
				{
					return;
				}

				AskWearHat(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.HAT)
				{
					player.inventory.removeItem(page, index);

					AskWearHat(jar.item.GetAsset<ItemHatAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearHat(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemHatAsset asset = Assets.find(EAssetType.ITEM, id) as ItemHatAsset;
			askWearHat(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearHat.")]
		public void askWearHat(ItemHatAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearHat(asset, quality, itemState, playEffect);
		}

		public void AskWearHat(ItemHatAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemHatAsset currentAsset = hatAsset;
			byte currentQuality = hatQuality;
			IItemState currentState = hatItemState;

			SendWearHatV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapHat(byte page, byte x, byte y)
		{
			if (page == 255 && hatAsset == null)
			{
				// Client wants to remove hat, but we are already not wearing hat.
				return;
			}

			if (Provider.isServer)
			{
				ReceiveSwapHatRequest(page, x, y);
			}
			else
			{
				SendSwapHatRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
			}
		}

		[System.Obsolete]
		public void tellWearBackpack(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearBackpack(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearBackpackV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearBackpack = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearBackpack));

		[Obsolete("Marked for removal. Use ReceiveWearBackpackV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearBackpack))]
		public void ReceiveWearBackpack(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemBackpackAsset backpackAsset = Assets.find<ItemBackpackAsset>(id);
			IItemState itemState = backpackAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearBackpackV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearBackpackV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearBackpackV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearBackpackV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.backpackGuid = id;
			backpackQuality = quality;
			backpackState = state?.ToLegacyState() ?? new byte[0];
			backpackItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.backpackGuid = id;
				characterClothes.apply();

				Characters.active.backpackRef = new AssetReference<ItemBackpackAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.BACKPACK, backpackAsset, backpackQuality, backpackItemState);
			OnClothingUpdated?.Invoke(ref p);
			onBackpackUpdated?.Invoke(backpackAsset?.id ?? 0, quality, backpackItemState?.ToLegacyState() ?? new byte[0]);


			OnBackpackChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.backpackAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.backpackAsset != null)
			{
				player.PlayAudioReference(thirdClothes.backpackAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapBackpack(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapBackpackRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapBackpackRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapBackpackRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapBackpack))]
		public void ReceiveSwapBackpackRequest(byte page, byte x, byte y)
		{
			if (player.equipment.checkSelection(PlayerInventory.BACKPACK))
			{
				if (player.equipment.isBusy)
				{
					return;
				}

				player.equipment.dequip();
			}

			if (page == 255)
			{
				if (backpackAsset == null)
				{
					return;
				}

				AskWearBackpack(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.BACKPACK)
				{
					player.inventory.removeItem(page, index);

					AskWearBackpack(jar.item.GetAsset<ItemBackpackAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearBackpack(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemBackpackAsset asset = Assets.find(EAssetType.ITEM, id) as ItemBackpackAsset;
			askWearBackpack(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearBackpack.")]
		public void askWearBackpack(ItemBackpackAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearBackpack(asset, quality, itemState, playEffect);
		}

		public void AskWearBackpack(ItemBackpackAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemBackpackAsset currentAsset = backpackAsset;
			byte currentQuality = backpackQuality;
			IItemState currentState = backpackItemState;

			SendWearBackpackV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapBackpack(byte page, byte x, byte y)
		{
			if (page == 255 && backpackAsset == null)
			{
				// Client wants to remove backpack, but we are already not wearing backpack.
				return;
			}

			SendSwapBackpackRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete]
		public void tellVisualToggle(CSteamID steamID, byte index, bool toggle)
		{
			ReceiveVisualToggleState((EVisualToggleType) index, toggle);
		}

		private static readonly ClientInstanceMethod<EVisualToggleType, bool> SendVisualToggleState = ClientInstanceMethod<EVisualToggleType, bool>.Get(typeof(PlayerClothing), nameof(ReceiveVisualToggleState));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellVisualToggle))]
		public void ReceiveVisualToggleState(EVisualToggleType type, bool toggle)
		{
			switch (type)
			{
				case EVisualToggleType.COSMETIC:
					if (thirdClothes != null)
					{
						thirdClothes.isVisual = toggle;
						thirdClothes.apply();
					}

					if (firstClothes != null)
					{
						firstClothes.isVisual = toggle;
						firstClothes.apply();
					}

					if (characterClothes != null)
					{
						characterClothes.isVisual = toggle;
						characterClothes.apply();
					}
					break;

				case EVisualToggleType.SKIN:
					isSkinned = toggle;

					if (player.equipment != null)
					{
						player.equipment.applySkinVisual();
						player.equipment.applyMythicVisual();
					}
					break;

				case EVisualToggleType.MYTHIC:
					if (thirdClothes != null)
					{
						thirdClothes.isMythic = toggle;
						thirdClothes.apply();
					}

					if (firstClothes != null)
					{
						firstClothes.isMythic = toggle;
						firstClothes.apply();
					}

					if (characterClothes != null)
					{
						characterClothes.isMythic = toggle;
						characterClothes.apply();
					}

					if (player.equipment != null)
					{
						player.equipment.applyMythicVisual();
					}
					break;
			}

			VisualToggleChanged?.Invoke(this);
		}

		public void ServerSetVisualToggleState(EVisualToggleType type, bool isVisible)
		{
			SendVisualToggleState.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), type, isVisible);
		}

		[System.Obsolete]
		public void askVisualToggle(CSteamID steamID, byte index)
		{
			if (index > 2)
				return;

			EVisualToggleType type = (EVisualToggleType) index;
			ReceiveVisualToggleRequest(type);
		}

		private static readonly ServerInstanceMethod<EVisualToggleType> SendVisualToggleRequest = ServerInstanceMethod<EVisualToggleType>.Get(typeof(PlayerClothing), nameof(ReceiveVisualToggleRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askVisualToggle))]
		public void ReceiveVisualToggleRequest(EVisualToggleType type)
		{
			switch (type)
			{
				case EVisualToggleType.COSMETIC:
					SendVisualToggleState.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), type, !isVisual);
					break;
				case EVisualToggleType.SKIN:
					SendVisualToggleState.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), type, !isSkinned);
					break;
				case EVisualToggleType.MYTHIC:
					SendVisualToggleState.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), type, !isMythic);
					break;
			}
		}

		public void sendVisualToggle(EVisualToggleType type)
		{
			SendVisualToggleRequest.Invoke(GetNetId(), ENetReliability.Unreliable, type);
		}

		[System.Obsolete]
		public void tellWearVest(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearVest(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearVestV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearVest = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearVest));

		[Obsolete("Marked for removal. Use ReceiveWearVestV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearVest))]
		public void ReceiveWearVest(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemVestAsset vestAsset = Assets.find<ItemVestAsset>(id);
			IItemState itemState = vestAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearVestV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearVestV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearVestV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearVestV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.vestGuid = id;
			vestQuality = quality;
			vestState = state?.ToLegacyState() ?? new byte[0];
			vestItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.vestGuid = id;
				characterClothes.apply();

				Characters.active.vestRef = new AssetReference<ItemVestAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.VEST, vestAsset, vestQuality, vestItemState);
			OnClothingUpdated?.Invoke(ref p);
			onVestUpdated?.Invoke(vestAsset?.id ?? 0, quality, vestItemState?.ToLegacyState() ?? new byte[0]);


			OnVestChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.vestAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.vestAsset != null)
			{
				player.PlayAudioReference(thirdClothes.vestAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapVest(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapVestRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapVestRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapVestRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapVest))]
		public void ReceiveSwapVestRequest(byte page, byte x, byte y)
		{
			if (player.equipment.checkSelection(PlayerInventory.VEST))
			{
				if (player.equipment.isBusy)
				{
					return;
				}

				player.equipment.dequip();
			}

			if (page == 255)
			{
				if (vestAsset == null)
				{
					return;
				}

				AskWearVest(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.VEST)
				{
					player.inventory.removeItem(page, index);

					AskWearVest(jar.item.GetAsset<ItemVestAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearVest(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemVestAsset asset = Assets.find(EAssetType.ITEM, id) as ItemVestAsset;
			askWearVest(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearVest.")]
		public void askWearVest(ItemVestAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearVest(asset, quality, itemState, playEffect);
		}

		public void AskWearVest(ItemVestAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemVestAsset currentAsset = vestAsset;
			byte currentQuality = vestQuality;
			IItemState currentState = vestItemState;

			SendWearVestV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapVest(byte page, byte x, byte y)
		{
			if (page == 255 && vestAsset == null)
			{
				// Client wants to remove vest, but we are already not wearing vest.
				return;
			}

			SendSwapVestRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete]
		public void tellWearMask(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearMask(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearMaskV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearMask = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearMask));

		[Obsolete("Marked for removal. Use ReceiveWearMaskV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearMask))]
		public void ReceiveWearMask(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemMaskAsset maskAsset = Assets.find<ItemMaskAsset>(id);
			IItemState itemState = maskAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearMaskV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearMaskV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearMaskV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearMaskV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.maskGuid = id;
			maskQuality = quality;
			maskState = state?.ToLegacyState() ?? new byte[0];
			maskItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.maskGuid = id;
				characterClothes.apply();

				Characters.active.maskRef = new AssetReference<ItemMaskAsset>(id);
			}

			UpdateStatModifiers();
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.MASK, maskAsset, maskQuality, maskItemState);
			OnClothingUpdated?.Invoke(ref p);
			onMaskUpdated?.Invoke(maskAsset?.id ?? 0, quality, maskItemState?.ToLegacyState() ?? new byte[0]);


			OnMaskChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.maskAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.maskAsset != null)
			{
				player.PlayAudioReference(thirdClothes.maskAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapMask(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapMaskRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapMaskRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapMaskRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapMask))]
		public void ReceiveSwapMaskRequest(byte page, byte x, byte y)
		{
			if (page == 255)
			{
				if (maskAsset == null)
				{
					return;
				}

				AskWearMask(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.MASK)
				{
					player.inventory.removeItem(page, index);

					AskWearMask(jar.item.GetAsset<ItemMaskAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearMask(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemMaskAsset asset = Assets.find(EAssetType.ITEM, id) as ItemMaskAsset;
			askWearMask(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearMask.")]
		public void askWearMask(ItemMaskAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearMask(asset, quality, itemState, playEffect);
		}

		public void AskWearMask(ItemMaskAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemMaskAsset currentAsset = maskAsset;
			byte currentQuality = maskQuality;
			IItemState currentState = maskItemState;

			SendWearMaskV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapMask(byte page, byte x, byte y)
		{
			if (page == 255 && maskAsset == null)
			{
				// Client wants to remove mask, but we are already not wearing mask.
				return;
			}

			SendSwapMaskRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete]
		public void tellWearGlasses(CSteamID steamID, ushort id, byte quality, byte[] state)
		{
			Asset asset = Assets.find(EAssetType.ITEM, id);
			ReceiveWearGlasses(asset?.GUID ?? System.Guid.Empty, quality, state, false);
		}

		[Obsolete("Marked for removal. Use SendWearGlassesV2 instead.")]
		private static readonly ClientInstanceMethod<System.Guid, byte, byte[], bool> SendWearGlasses = ClientInstanceMethod<System.Guid, byte, byte[], bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearGlasses));

		[Obsolete("Marked for removal. Use ReceiveWearGlassesV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellWearGlasses))]
		public void ReceiveWearGlasses(System.Guid id, byte quality, byte[] state, bool playEffect)
		{
			ItemGlassesAsset glassesAsset = Assets.find<ItemGlassesAsset>(id);
			IItemState itemState = glassesAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			ReceiveWearGlassesV2(id, quality, itemState, playEffect);
		}

		private static readonly ClientInstanceMethod<System.Guid, byte, IItemState, bool> SendWearGlassesV2 = ClientInstanceMethod<System.Guid, byte, IItemState, bool>.Get(typeof(PlayerClothing), nameof(ReceiveWearGlassesV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveWearGlassesV2(System.Guid id, byte quality, IItemState state, bool playEffect)
		{
			if (thirdClothes == null)
			{
				return;
			}

			thirdClothes.glassesGuid = id;
			glassesQuality = quality;
			glassesState = state?.ToLegacyState() ?? new byte[0];
			glassesItemState = state;
			thirdClothes.apply();

			if (characterClothes != null)
			{
				characterClothes.glassesGuid = id;
				characterClothes.apply();

				Characters.active.glassesRef = new AssetReference<ItemGlassesAsset>(id);
			}
			ClothingUpdatedParameters p = new ClothingUpdatedParameters(EClothingType.GLASSES, glassesAsset, glassesQuality, glassesItemState);
			OnClothingUpdated?.Invoke(ref p);
			onGlassesUpdated?.Invoke(glassesAsset?.id ?? 0, quality, glassesItemState?.ToLegacyState() ?? new byte[0]);


			UpdateStatModifiers();

			OnGlassesChanged_Global?.Invoke(this);

			if (channel.IsLocalPlayer && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.glassesAsset);
			}

#if !DEDICATED_SERVER
			if (playEffect && thirdClothes.glassesAsset != null)
			{
				player.PlayAudioReference(thirdClothes.glassesAsset.wearAudio);
			}
#endif // !DEDICATED_SERVER
		}

		[System.Obsolete]
		public void askSwapGlasses(CSteamID steamID, byte page, byte x, byte y)
		{
			ReceiveSwapGlassesRequest(page, x, y);
		}

		private static readonly ServerInstanceMethod<byte, byte, byte> SendSwapGlassesRequest = ServerInstanceMethod<byte, byte, byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapGlassesRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapGlasses))]
		public void ReceiveSwapGlassesRequest(byte page, byte x, byte y)
		{
			if (page == 255)
			{
				if (glassesAsset == null)
				{
					return;
				}

				AskWearGlasses(null, 0, null, true);
			}
			else
			{
				byte index = player.inventory.getIndex(page, x, y);

				if (index == 255)
				{
					return;
				}

				ItemJar jar = player.inventory.getItem(page, index);
				ItemAsset asset = jar.GetAsset();

				if (asset != null && asset.type == EItemType.GLASSES)
				{
					player.inventory.removeItem(page, index);

					AskWearGlasses(jar.item.GetAsset<ItemGlassesAsset>(), jar.item.quality, jar.item.itemState, true);
				}
			}
		}

		[Obsolete("Marked for removal.")]
		public void askWearGlasses(ushort id, byte quality, byte[] state, bool playEffect)
		{
			ItemGlassesAsset asset = Assets.find(EAssetType.ITEM, id) as ItemGlassesAsset;
			askWearGlasses(asset, quality, state, playEffect);
		}

		[Obsolete("Marked for removal. Use AskWearGlasses.")]
		public void askWearGlasses(ItemGlassesAsset asset, byte quality, byte[] state, bool playEffect)
		{
			IItemState itemState = asset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			AskWearGlasses(asset, quality, itemState, playEffect);
		}

		public void AskWearGlasses(ItemGlassesAsset asset, byte quality, IItemState state, bool playEffect)
		{
			ItemGlassesAsset currentAsset = glassesAsset;
			byte currentQuality = glassesQuality;
			IItemState currentState = glassesItemState;

			SendWearGlassesV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), asset?.GUID ?? System.Guid.Empty, quality, state, playEffect);

			if (currentAsset != null)
			{
				player.inventory.forceAddItem(new Item(currentAsset, 1, currentQuality, currentState), false);
			}
		}

		public void sendSwapGlasses(byte page, byte x, byte y)
		{
			if (page == 255 && glassesAsset == null)
			{
				// Client wants to remove glasses, but we are already not wearing glasses.
				return;
			}

			SendSwapGlassesRequest.Invoke(GetNetId(), ENetReliability.Unreliable, page, x, y);
		}

		[System.Obsolete("Marked for removal.")]
		public void tellClothing(CSteamID steamID, ushort newShirt, byte newShirtQuality, byte[] newShirtState, ushort newPants, byte newPantsQuality, byte[] newPantsState, ushort newHat, byte newHatQuality, byte[] newHatState, ushort newBackpack, byte newBackpackQuality, byte[] newBackpackState, ushort newVest, byte newVestQuality, byte[] newVestState, ushort newMask, byte newMaskQuality, byte[] newMaskState, ushort newGlasses, byte newGlassesQuality, byte[] newGlassesState, bool newVisual, bool newSkinned, bool newMythic)
		{ }

		[Obsolete("Marked for removal. Use SendClothingStateV2 instead.")]
		private static readonly ClientInstanceMethod SendClothingState = ClientInstanceMethod.Get(typeof(PlayerClothing), nameof(ReceiveClothingState));

		[Obsolete("Marked for removal. Use ReceiveClothingStateV2 instead.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveClothingState(in ClientInvocationContext context)
		{
			NetPakReader reader = context.reader;
			System.Guid newShirt;
			reader.ReadGuid(out newShirt);
			byte newShirtQuality;
			reader.ReadUInt8(out newShirtQuality);
			byte[] newShirtState;
			reader.ReadStateArray(out newShirtState);
			System.Guid newPants;
			reader.ReadGuid(out newPants);
			byte newPantsQuality;
			reader.ReadUInt8(out newPantsQuality);
			byte[] newPantsState;
			reader.ReadStateArray(out newPantsState);
			System.Guid newHat;
			reader.ReadGuid(out newHat);
			byte newHatQuality;
			reader.ReadUInt8(out newHatQuality);
			byte[] newHatState;
			reader.ReadStateArray(out newHatState);
			System.Guid newBackpack;
			reader.ReadGuid(out newBackpack);
			byte newBackpackQuality;
			reader.ReadUInt8(out newBackpackQuality);
			byte[] newBackpackState;
			reader.ReadStateArray(out newBackpackState);
			System.Guid newVest;
			reader.ReadGuid(out newVest);
			byte newVestQuality;
			reader.ReadUInt8(out newVestQuality);
			byte[] newVestState;
			reader.ReadStateArray(out newVestState);
			System.Guid newMask;
			reader.ReadGuid(out newMask);
			byte newMaskQuality;
			reader.ReadUInt8(out newMaskQuality);
			byte[] newMaskState;
			reader.ReadStateArray(out newMaskState);
			System.Guid newGlasses;
			reader.ReadGuid(out newGlasses);
			byte newGlassesQuality;
			reader.ReadUInt8(out newGlassesQuality);
			byte[] newGlassesState;
			reader.ReadStateArray(out newGlassesState);
			bool newVisual;
			reader.ReadBit(out newVisual);
			bool newSkinned;
			reader.ReadBit(out newSkinned);
			bool newMythic;
			reader.ReadBit(out newMythic);

			ReceiveClothingStateInternal(newShirt, newShirtQuality, CreateItemStateFromLegacy(Assets.find<ItemShirtAsset>(newShirt), newShirtState),
				newPants, newPantsQuality, CreateItemStateFromLegacy(Assets.find<ItemPantsAsset>(newPants), newPantsState),
				newHat, newHatQuality, CreateItemStateFromLegacy(Assets.find<ItemHatAsset>(newHat), newHatState),
				newBackpack, newBackpackQuality, CreateItemStateFromLegacy(Assets.find<ItemBackpackAsset>(newBackpack), newBackpackState),
				newVest, newVestQuality, CreateItemStateFromLegacy(Assets.find<ItemVestAsset>(newVest), newVestState),
				newMask, newMaskQuality, CreateItemStateFromLegacy(Assets.find<ItemMaskAsset>(newMask), newMaskState),
				newGlasses, newGlassesQuality, CreateItemStateFromLegacy(Assets.find<ItemGlassesAsset>(newGlasses), newGlassesState),
				newVisual, newSkinned, newMythic);
		}

		private static readonly ClientInstanceMethod SendClothingStateV2 = ClientInstanceMethod.Get(typeof(PlayerClothing), nameof(ReceiveClothingStateV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER)]
		public void ReceiveClothingStateV2(in ClientInvocationContext context)
		{
			NetPakReader reader = context.reader;
			System.Guid newShirt;
			reader.ReadGuid(out newShirt);
			byte newShirtQuality;
			reader.ReadUInt8(out newShirtQuality);
			IItemState newShirtState;
			reader.ReadTypedItemState(out newShirtState);
			System.Guid newPants;
			reader.ReadGuid(out newPants);
			byte newPantsQuality;
			reader.ReadUInt8(out newPantsQuality);
			IItemState newPantsState;
			reader.ReadTypedItemState(out newPantsState);
			System.Guid newHat;
			reader.ReadGuid(out newHat);
			byte newHatQuality;
			reader.ReadUInt8(out newHatQuality);
			IItemState newHatState;
			reader.ReadTypedItemState(out newHatState);
			System.Guid newBackpack;
			reader.ReadGuid(out newBackpack);
			byte newBackpackQuality;
			reader.ReadUInt8(out newBackpackQuality);
			IItemState newBackpackState;
			reader.ReadTypedItemState(out newBackpackState);
			System.Guid newVest;
			reader.ReadGuid(out newVest);
			byte newVestQuality;
			reader.ReadUInt8(out newVestQuality);
			IItemState newVestState;
			reader.ReadTypedItemState(out newVestState);
			System.Guid newMask;
			reader.ReadGuid(out newMask);
			byte newMaskQuality;
			reader.ReadUInt8(out newMaskQuality);
			IItemState newMaskState;
			reader.ReadTypedItemState(out newMaskState);
			System.Guid newGlasses;
			reader.ReadGuid(out newGlasses);
			byte newGlassesQuality;
			reader.ReadUInt8(out newGlassesQuality);
			IItemState newGlassesState;
			reader.ReadTypedItemState(out newGlassesState);
			bool newVisual;
			reader.ReadBit(out newVisual);
			bool newSkinned;
			reader.ReadBit(out newSkinned);
			bool newMythic;
			reader.ReadBit(out newMythic);

			ReceiveClothingStateInternal(newShirt, newShirtQuality, newShirtState, newPants, newPantsQuality, newPantsState, newHat, newHatQuality, newHatState, newBackpack, newBackpackQuality, newBackpackState, newVest, newVestQuality, newVestState, newMask, newMaskQuality, newMaskState, newGlasses, newGlassesQuality, newGlassesState, newVisual, newSkinned, newMythic);
		}

		private void ReceiveClothingStateInternal(System.Guid newShirt, byte newShirtQuality, IItemState newShirtState, System.Guid newPants, byte newPantsQuality, IItemState newPantsState, System.Guid newHat, byte newHatQuality, IItemState newHatState, System.Guid newBackpack, byte newBackpackQuality, IItemState newBackpackState, System.Guid newVest, byte newVestQuality, IItemState newVestState, System.Guid newMask, byte newMaskQuality, IItemState newMaskState, System.Guid newGlasses, byte newGlassesQuality, IItemState newGlassesState, bool newVisual, bool newSkinned, bool newMythic)
		{
			Profiler.BeginSample("tellClothing");
			player.animator.NotifyClothingIsVisible();

			if (channel.IsLocalPlayer)
			{
				Player.isLoadingClothing = false;
			}

			if (thirdClothes != null)
			{
				Profiler.BeginSample("Update Third-Person Clothes");
				thirdClothes.face = channel.owner.face;
				thirdClothes.hair = channel.owner.hair;
				thirdClothes.beard = channel.owner.beard;

				thirdClothes.skin = channel.owner.skin;
				thirdClothes.color = channel.owner.color;
				thirdClothes.BeardColor = channel.owner.BeardColor;

				thirdClothes.shirtGuid = newShirt;
				shirtQuality = newShirtQuality;
				shirtItemState = newShirtState;
				shirtState = newShirtState?.ToLegacyState() ?? new byte[0];
				thirdClothes.pantsGuid = newPants;
				pantsQuality = newPantsQuality;
				pantsItemState = newPantsState;
				pantsState = newPantsState?.ToLegacyState() ?? new byte[0];
				thirdClothes.hatGuid = newHat;
				hatQuality = newHatQuality;
				hatItemState = newHatState;
				hatState = newHatState?.ToLegacyState() ?? new byte[0];
				thirdClothes.backpackGuid = newBackpack;
				backpackQuality = newBackpackQuality;
				backpackItemState = newBackpackState;
				backpackState = newBackpackState?.ToLegacyState() ?? new byte[0];
				thirdClothes.vestGuid = newVest;
				vestQuality = newVestQuality;
				vestItemState = newVestState;
				vestState = newVestState?.ToLegacyState() ?? new byte[0];
				thirdClothes.maskGuid = newMask;
				maskQuality = newMaskQuality;
				maskItemState = newMaskState;
				maskState = newMaskState?.ToLegacyState() ?? new byte[0];
				thirdClothes.glassesGuid = newGlasses;
				glassesQuality = newGlassesQuality;
				glassesItemState = newGlassesState;
				glassesState = newGlassesState?.ToLegacyState() ?? new byte[0];

				thirdClothes.isVisual = newVisual;
				thirdClothes.isMythic = newMythic;

				thirdClothes.apply();
				Profiler.EndSample();
			}

			if (firstClothes != null)
			{
				Profiler.BeginSample("Update First-Person Clothes");
				firstClothes.skin = channel.owner.skin;
				firstClothes.shirtGuid = newShirt;

				firstClothes.isVisual = newVisual;
				firstClothes.isMythic = newMythic;

				firstClothes.apply();
				Profiler.EndSample();
			}

			if (characterClothes != null)
			{
				Profiler.BeginSample("Update Preview Clothes");
				characterClothes.face = channel.owner.face;
				characterClothes.hair = channel.owner.hair;
				characterClothes.beard = channel.owner.beard;

				characterClothes.skin = channel.owner.skin;
				characterClothes.color = channel.owner.color;
				characterClothes.BeardColor = channel.owner.BeardColor;

				characterClothes.shirtGuid = newShirt;
				characterClothes.pantsGuid = newPants;
				characterClothes.hatGuid = newHat;
				characterClothes.backpackGuid = newBackpack;
				characterClothes.vestGuid = newVest;
				characterClothes.maskGuid = newMask;
				characterClothes.glassesGuid = newGlasses;

				characterClothes.isVisual = newVisual;
				characterClothes.isMythic = newMythic;

				characterClothes.apply();

				Characters.active.shirtRef = new AssetReference<ItemShirtAsset>(newShirt);
				Characters.active.pantsRef = new AssetReference<ItemPantsAsset>(newPants);
				Characters.active.hatRef = new AssetReference<ItemHatAsset>(newHat);
				Characters.active.backpackRef = new AssetReference<ItemBackpackAsset>(newBackpack);
				Characters.active.vestRef = new AssetReference<ItemVestAsset>(newVest);
				Characters.active.maskRef = new AssetReference<ItemMaskAsset>(newMask);
				Characters.active.glassesRef = new AssetReference<ItemGlassesAsset>(newGlasses);
				Characters.hasPlayed = true;
				Profiler.EndSample();
			}

			isSkinned = newSkinned;
			player.equipment.applySkinVisual();
			player.equipment.applyMythicVisual();

			UpdateStatModifiers();

			Profiler.BeginSample("Invoke Events");
			ClothingUpdatedParameters pShirt = new ClothingUpdatedParameters(EClothingType.SHIRT, shirtAsset, newShirtQuality, newShirtState);
			OnClothingUpdated?.Invoke(ref pShirt);
			onShirtUpdated?.Invoke(shirtAsset?.id ?? 0, newShirtQuality, newShirtState?.ToLegacyState() ?? new byte[0]);

			OnShirtChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pPants = new ClothingUpdatedParameters(EClothingType.PANTS, pantsAsset, newPantsQuality, newPantsState);
			OnClothingUpdated?.Invoke(ref pPants);
			onPantsUpdated?.Invoke(pantsAsset?.id ?? 0, newPantsQuality, newPantsState?.ToLegacyState() ?? new byte[0]);

			OnPantsChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pHat = new ClothingUpdatedParameters(EClothingType.HAT, hatAsset, newHatQuality, newHatState);
			OnClothingUpdated?.Invoke(ref pHat);
			onHatUpdated?.Invoke(hatAsset?.id ?? 0, newHatQuality, newHatState?.ToLegacyState() ?? new byte[0]);

			OnHatChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pBackpack = new ClothingUpdatedParameters(EClothingType.BACKPACK, backpackAsset, newBackpackQuality, newBackpackState);
			OnClothingUpdated?.Invoke(ref pBackpack);
			onBackpackUpdated?.Invoke(backpackAsset?.id ?? 0, newBackpackQuality, newBackpackState?.ToLegacyState() ?? new byte[0]);

			OnBackpackChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pVest = new ClothingUpdatedParameters(EClothingType.VEST, vestAsset, newVestQuality, newVestState);
			OnClothingUpdated?.Invoke(ref pVest);
			onVestUpdated?.Invoke(vestAsset?.id ?? 0, newVestQuality, newVestState?.ToLegacyState() ?? new byte[0]);

			OnVestChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pMask = new ClothingUpdatedParameters(EClothingType.MASK, maskAsset, newMaskQuality, newMaskState);
			OnClothingUpdated?.Invoke(ref pMask);
			onMaskUpdated?.Invoke(maskAsset?.id ?? 0, newMaskQuality, newMaskState?.ToLegacyState() ?? new byte[0]);

			OnMaskChanged_Global?.Invoke(this);

			ClothingUpdatedParameters pGlasses = new ClothingUpdatedParameters(EClothingType.GLASSES, glassesAsset, newGlassesQuality, newGlassesState);
			OnClothingUpdated?.Invoke(ref pGlasses);
			onGlassesUpdated?.Invoke(glassesAsset?.id ?? 0, newGlassesQuality, newGlassesState?.ToLegacyState() ?? new byte[0]);

			OnGlassesChanged_Global?.Invoke(this);

			Profiler.EndSample();
			Profiler.EndSample();

			if (channel.IsLocalPlayer && thirdClothes != null && !Provider.isServer)
			{
				ClientAssetIntegrity.QueueRequest(thirdClothes.shirtAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.pantsAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.hatAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.backpackAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.vestAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.maskAsset);
				ClientAssetIntegrity.QueueRequest(thirdClothes.glassesAsset);
			}
		}

		[Obsolete("Marked for removal. Use version that takes item assets.")]
		public void updateClothes(ushort newShirt, byte newShirtQuality, byte[] newShirtState, ushort newPants, byte newPantsQuality, byte[] newPantsState, ushort newHat, byte newHatQuality, byte[] newHatState, ushort newBackpack, byte newBackpackQuality, byte[] newBackpackState, ushort newVest, byte newVestQuality, byte[] newVestState, ushort newMask, byte newMaskQuality, byte[] newMaskState, ushort newGlasses, byte newGlassesQuality, byte[] newGlassesState)
		{
			ItemShirtAsset newShirtAsset = Assets.find(EAssetType.ITEM, newShirt) as ItemShirtAsset;
			ItemPantsAsset newPantsAsset = Assets.find(EAssetType.ITEM, newPants) as ItemPantsAsset;
			ItemHatAsset newHatAsset = Assets.find(EAssetType.ITEM, newHat) as ItemHatAsset;
			ItemBackpackAsset newBackpackAsset = Assets.find(EAssetType.ITEM, newBackpack) as ItemBackpackAsset;
			ItemVestAsset newVestAsset = Assets.find(EAssetType.ITEM, newVest) as ItemVestAsset;
			ItemMaskAsset newMaskAsset = Assets.find(EAssetType.ITEM, newMask) as ItemMaskAsset;
			ItemGlassesAsset newGlassesAsset = Assets.find(EAssetType.ITEM, newGlasses) as ItemGlassesAsset;

			UpdateClothes(newShirtAsset, newShirtQuality, CreateItemStateFromLegacy(newShirtAsset, newShirtState),
				newPantsAsset, newPantsQuality, CreateItemStateFromLegacy(newPantsAsset, newPantsState),
				newHatAsset, newHatQuality, CreateItemStateFromLegacy(newHatAsset, newHatState),
				newBackpackAsset, newBackpackQuality, CreateItemStateFromLegacy(newBackpackAsset, newBackpackState),
				newVestAsset, newVestQuality, CreateItemStateFromLegacy(newVestAsset, newVestState),
				newMaskAsset, newMaskQuality, CreateItemStateFromLegacy(newMaskAsset, newMaskState),
				newGlassesAsset, newGlassesQuality, CreateItemStateFromLegacy(newGlassesAsset, newGlassesState));
		}

		public void UpdateClothes(ItemShirtAsset newShirt, byte newShirtQuality, IItemState newShirtState,
			ItemPantsAsset newPants, byte newPantsQuality, IItemState newPantsState,
			ItemHatAsset newHat, byte newHatQuality, IItemState newHatState,
			ItemBackpackAsset newBackpack, byte newBackpackQuality, IItemState newBackpackState,
			ItemVestAsset newVest, byte newVestQuality, IItemState newVestState,
			ItemMaskAsset newMask, byte newMaskQuality, IItemState newMaskState,
			ItemGlassesAsset newGlasses, byte newGlassesQuality, IItemState newGlassesState)
		{
			// If changing this remember to change WriteClothingState.
			SendClothingStateV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), (NetPakWriter writer) =>
			{
				writer.WriteGuid(newShirt?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newShirtQuality);
				writer.WriteTypedItemState(newShirtState);
				writer.WriteGuid(newPants?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newPantsQuality);
				writer.WriteTypedItemState(newPantsState);
				writer.WriteGuid(newHat?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newHatQuality);
				writer.WriteTypedItemState(newHatState);
				writer.WriteGuid(newBackpack?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newBackpackQuality);
				writer.WriteTypedItemState(newBackpackState);
				writer.WriteGuid(newVest?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newVestQuality);
				writer.WriteTypedItemState(newVestState);
				writer.WriteGuid(newMask?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newMaskQuality);
				writer.WriteTypedItemState(newMaskState);
				writer.WriteGuid(newGlasses?.GUID ?? System.Guid.Empty);
				writer.WriteUInt8(newGlassesQuality);
				writer.WriteTypedItemState(newGlassesState);
				writer.WriteBit(isVisual);
				writer.WriteBit(isSkinned);
				writer.WriteBit(isMythic);
			});
		}

		[System.Obsolete("Marked for removal.")]
		public void askClothing(CSteamID steamID)
		{ }

		private void WriteClothingState(NetPakWriter writer)
		{
			// If changing this remember to change UpdateClothes.
			writer.WriteGuid(shirtAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(shirtQuality);
			writer.WriteTypedItemState(shirtItemState);
			writer.WriteGuid(pantsAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(pantsQuality);
			writer.WriteTypedItemState(pantsItemState);
			writer.WriteGuid(hatAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(hatQuality);
			writer.WriteTypedItemState(hatItemState);
			writer.WriteGuid(backpackAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(backpackQuality);
			writer.WriteTypedItemState(backpackItemState);
			writer.WriteGuid(vestAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(vestQuality);
			writer.WriteTypedItemState(vestItemState);
			writer.WriteGuid(maskAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(maskQuality);
			writer.WriteTypedItemState(maskItemState);
			writer.WriteGuid(glassesAsset?.GUID ?? System.Guid.Empty);
			writer.WriteUInt8(glassesQuality);
			writer.WriteTypedItemState(glassesItemState);
			writer.WriteBit(isVisual);
			writer.WriteBit(isSkinned);
			writer.WriteBit(isMythic);
		}

		internal void SendInitialPlayerState(SteamPlayer client)
		{
			SendClothingStateV2.Invoke(GetNetId(), ENetReliability.Reliable, client.transportConnection, WriteClothingState);
		}

		internal void SendInitialPlayerState(List<ITransportConnection> transportConnections)
		{
			SendClothingStateV2.Invoke(GetNetId(), ENetReliability.Reliable, transportConnections, WriteClothingState);
		}

		[System.Obsolete]
		public void tellSwapFace(CSteamID steamID, byte index)
		{
			ReceiveFaceState(index);
		}

		private static readonly ClientInstanceMethod<byte> SendFaceState = ClientInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveFaceState));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, legacyName = nameof(tellSwapFace))]
		public void ReceiveFaceState(byte index)
		{
			channel.owner.face = index;

			if (thirdClothes != null)
			{
				thirdClothes.face = channel.owner.face;
				thirdClothes.apply();
			}

			if (characterClothes != null)
			{
				characterClothes.face = channel.owner.face;
				characterClothes.apply();
			}
		}

		public bool ServerSetFace(byte index)
		{
			if (index >= Customization.FACES_FREE + Customization.FACES_PRO)
			{
				return false;
			}

			if (!channel.owner.isPro && index >= Customization.FACES_FREE)
			{
				return false;
			}

			SendFaceState.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), index);
			return true;
		}

		[System.Obsolete]
		public void askSwapFace(CSteamID steamID, byte index)
		{
			ReceiveSwapFaceRequest(index);
		}

		private static readonly ServerInstanceMethod<byte> SendSwapFaceRequest = ServerInstanceMethod<byte>.Get(typeof(PlayerClothing), nameof(ReceiveSwapFaceRequest));
		[SteamCall(ESteamCallValidation.ONLY_FROM_OWNER, ratelimitHz = 2, legacyName = nameof(askSwapFace))]
		public void ReceiveSwapFaceRequest(byte index)
		{
			ServerSetFace(index);
		}

		public void sendSwapFace(byte index)
		{
			SendSwapFaceRequest.Invoke(GetNetId(), ENetReliability.Unreliable, index);
		}

		private void onStanceUpdated()
		{
			if (thirdClothes == null)
			{
				return;
			}

			if (player.movement.getVehicle() != null)
			{
				thirdClothes.hasBackpack = player.movement.getVehicle().passengers[player.movement.getSeat()].obj == null;
			}
			else
			{
				thirdClothes.hasBackpack = true;
			}
		}

		private void onLifeUpdated(bool isDead)
		{
			if (isDead)
			{
				if (Provider.isServer)
				{
					bool loseClothes = player.life.wasPvPDeath ? Provider.modeConfigData.Players.Lose_Clothes_PvP : Provider.modeConfigData.Players.Lose_Clothes_PvE;

					if (loseClothes)
					{
						if (shirtAsset != null && shirtAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(shirtAsset, 1, shirtQuality, shirtItemState), transform.position, false, true, true);
						}

						if (pantsAsset != null && pantsAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(pantsAsset, 1, pantsQuality, pantsItemState), transform.position, false, true, true);
						}

						if (hatAsset != null && hatAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(hatAsset, 1, hatQuality, hatItemState), transform.position, false, true, true);
						}

						if (backpackAsset != null && backpackAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(backpackAsset, 1, backpackQuality, backpackItemState), transform.position, false, true, true);
						}

						if (vestAsset != null && vestAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(vestAsset, 1, vestQuality, vestItemState), transform.position, false, true, true);
						}

						if (maskAsset != null && maskAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(maskAsset, 1, maskQuality, maskItemState), transform.position, false, true, true);
						}

						if (glassesAsset != null && glassesAsset.shouldDropOnDeath)
						{
							ItemManager.dropItem(new Item(glassesAsset, 1, glassesQuality, glassesItemState), transform.position, false, true, true);
						}

						thirdClothes.shirtAsset = null;
						shirtQuality = 0;
						thirdClothes.pantsAsset = null;
						pantsQuality = 0;
						thirdClothes.hatAsset = null;
						hatQuality = 0;
						thirdClothes.backpackAsset = null;
						backpackQuality = 0;
						thirdClothes.vestAsset = null;
						vestQuality = 0;
						thirdClothes.maskAsset = null;
						maskQuality = 0;
						thirdClothes.glassesAsset = null;
						glassesQuality = 0;

						shirtItemState = null;
						pantsItemState = null;
						hatItemState = null;
						backpackItemState = null;
						vestItemState = null;
						maskItemState = null;
						glassesItemState = null;

						shirtState = new byte[0];
						pantsState = new byte[0];
						hatState = new byte[0];
						backpackState = new byte[0];
						vestState = new byte[0];
						maskState = new byte[0];
						glassesState = new byte[0];

						SendClothingStateV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), WriteClothingState);
					}
				}
			}
		}

		internal void InitializePlayer()
		{
			if (!Dedicator.IsDedicatedServer)
			{
				player.stance.onStanceUpdated += onStanceUpdated;
			}

			if (channel.IsLocalPlayer)
			{
				if (player.first != null)
				{
					firstClothes = player.first.Find("Camera").Find("Viewmodel").GetComponent<HumanClothes>();
					firstClothes.isMine = true;
					firstClothes.ShouldHairOverridesUseFallbackColor = !player.channel.owner.isPro;
				}

				if (player.third != null)
				{
					thirdClothes = player.third.GetComponent<HumanClothes>();
					thirdClothes.ShouldHairOverridesUseFallbackColor = !player.channel.owner.isPro;
				}

				if (player.character != null)
				{
					characterClothes = player.character.GetComponent<HumanClothes>();
					characterClothes.ShouldHairOverridesUseFallbackColor = !player.channel.owner.isPro;
				}
			}
			else
			{
				if (player.third != null)
				{
					thirdClothes = player.third.GetComponent<HumanClothes>();
				}
			}

			if (firstClothes != null)
			{
				firstClothes.visualShirt = channel.owner.shirtItem;
				firstClothes.hand = channel.owner.IsLeftHanded;
			}

			if (thirdClothes != null)
			{
				thirdClothes.visualShirt = channel.owner.shirtItem;
				thirdClothes.visualPants = channel.owner.pantsItem;
				thirdClothes.visualHat = channel.owner.hatItem;
				thirdClothes.visualBackpack = channel.owner.backpackItem;
				thirdClothes.visualVest = channel.owner.vestItem;
				thirdClothes.visualMask = channel.owner.maskItem;
				thirdClothes.visualGlasses = channel.owner.glassesItem;
				thirdClothes.hand = channel.owner.IsLeftHanded;
			}

			if (characterClothes != null)
			{
				characterClothes.visualShirt = channel.owner.shirtItem;
				characterClothes.visualPants = channel.owner.pantsItem;
				characterClothes.visualHat = channel.owner.hatItem;
				characterClothes.visualBackpack = channel.owner.backpackItem;
				characterClothes.visualVest = channel.owner.vestItem;
				characterClothes.visualMask = channel.owner.maskItem;
				characterClothes.visualGlasses = channel.owner.glassesItem;
				characterClothes.hand = channel.owner.IsLeftHanded;
			}

			isSkinned = true;

			if (Provider.isServer)
			{
				load();

				player.life.onLifeUpdated += onLifeUpdated;
			}
		}

		private bool wasLoadCalled;

		public void load()
		{
			wasLoadCalled = true;

			thirdClothes.visualShirt = channel.owner.shirtItem;
			thirdClothes.visualPants = channel.owner.pantsItem;
			thirdClothes.visualHat = channel.owner.hatItem;
			thirdClothes.visualBackpack = channel.owner.backpackItem;
			thirdClothes.visualVest = channel.owner.vestItem;
			thirdClothes.visualMask = channel.owner.maskItem;
			thirdClothes.visualGlasses = channel.owner.glassesItem;

			if (PlayerSavedata.fileExists(channel.owner.playerID, "/Player/Clothing.dat") && Level.info.type == ELevelType.SURVIVAL)
			{
				River river = PlayerSavedata.openRiver(channel.owner.playerID, "/Player/Clothing.dat", true);
				byte version = river.readByte();

				if (version >= SAVEDATA_VERSION_REPLACED_ITEM_STATES)
				{
					thirdClothes.shirtGuid = river.readGUID();
					shirtQuality = river.readByte();
					thirdClothes.pantsGuid = river.readGUID();
					pantsQuality = river.readByte();
					thirdClothes.hatGuid = river.readGUID();
					hatQuality = river.readByte();
					thirdClothes.backpackGuid = river.readGUID();
					backpackQuality = river.readByte();
					thirdClothes.vestGuid = river.readGUID();
					vestQuality = river.readByte();
					thirdClothes.maskGuid = river.readGUID();
					maskQuality = river.readByte();
					thirdClothes.glassesGuid = river.readGUID();
					glassesQuality = river.readByte();

					thirdClothes.isVisual = river.readBoolean();
					isSkinned = river.readBoolean();
					thirdClothes.isMythic = river.readBoolean();

					shirtItemState = river.ReadItemState();
					pantsItemState = river.ReadItemState();
					hatItemState = river.ReadItemState();
					backpackItemState = river.ReadItemState();
					vestItemState = river.ReadItemState();
					maskItemState = river.ReadItemState();
					glassesItemState = river.ReadItemState();

					river.closeRiver();

					shirtState = shirtItemState?.ToLegacyState() ?? new byte[0];
					pantsState = pantsItemState?.ToLegacyState() ?? new byte[0];
					hatState = hatItemState?.ToLegacyState() ?? new byte[0];
					backpackState = backpackItemState?.ToLegacyState() ?? new byte[0];
					vestState = vestItemState?.ToLegacyState() ?? new byte[0];
					maskState = maskItemState?.ToLegacyState() ?? new byte[0];
					glassesState = glassesItemState?.ToLegacyState() ?? new byte[0];

					thirdClothes.apply();
					UpdateStatModifiers();

					return;
				}

				river.closeRiver();

				Block block = PlayerSavedata.readBlock(channel.owner.playerID, "/Player/Clothing.dat", 0);
				version = block.readByte();

				if (version > 1)
				{
					if (version > 6)
					{
						thirdClothes.shirtGuid = block.readGUID();
					}
					else
					{
						thirdClothes.shirtAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemShirtAsset;
					}

					shirtQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.pantsGuid = block.readGUID();
					}
					else
					{
						thirdClothes.pantsAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemPantsAsset;
					}

					pantsQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.hatGuid = block.readGUID();
					}
					else
					{
						thirdClothes.hatAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemHatAsset;
					}

					hatQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.backpackGuid = block.readGUID();
					}
					else
					{
						thirdClothes.backpackAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemBackpackAsset;
					}

					backpackQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.vestGuid = block.readGUID();
					}
					else
					{
						thirdClothes.vestAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemVestAsset;
					}

					vestQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.maskGuid = block.readGUID();
					}
					else
					{
						thirdClothes.maskAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemMaskAsset;
					}

					maskQuality = block.readByte();

					if (version > 6)
					{
						thirdClothes.glassesGuid = block.readGUID();
					}
					else
					{
						thirdClothes.glassesAsset = Assets.find(EAssetType.ITEM, block.readUInt16()) as ItemGlassesAsset;
					}

					glassesQuality = block.readByte();

					if (version > 2)
					{
						thirdClothes.isVisual = block.readBoolean();
					}

					if (version > 5)
					{
						isSkinned = block.readBoolean();
						thirdClothes.isMythic = block.readBoolean();
					}
					else
					{
						isSkinned = true;
						thirdClothes.isMythic = true;
					}

					if (version > 4)
					{
						shirtState = block.readByteArray();
						pantsState = block.readByteArray();
						hatState = block.readByteArray();
						backpackState = block.readByteArray();
						vestState = block.readByteArray();
						maskState = block.readByteArray();
						glassesState = block.readByteArray();
					}
					else
					{
						shirtState = new byte[0];
						pantsState = new byte[0];
						hatState = new byte[0];
						backpackState = new byte[0];
						vestState = new byte[0];
						maskState = new byte[0];
						glassesState = new byte[0];

						if (glasses == 334)
						{
							glassesState = new byte[1];
						}
					}

					shirtItemState = CreateItemStateFromLegacy(shirtAsset, shirtState);
					pantsItemState = CreateItemStateFromLegacy(pantsAsset, pantsState);
					hatItemState = CreateItemStateFromLegacy(hatAsset, hatState);
					backpackItemState = CreateItemStateFromLegacy(backpackAsset, backpackState);
					vestItemState = CreateItemStateFromLegacy(vestAsset, vestState);
					maskItemState = CreateItemStateFromLegacy(maskAsset, maskState);
					glassesItemState = CreateItemStateFromLegacy(glassesAsset, glassesState);

					shirtState = shirtItemState?.ToLegacyState() ?? new byte[0];
					pantsState = pantsItemState?.ToLegacyState() ?? new byte[0];
					hatState = hatItemState?.ToLegacyState() ?? new byte[0];
					backpackState = backpackItemState?.ToLegacyState() ?? new byte[0];
					vestState = vestItemState?.ToLegacyState() ?? new byte[0];
					maskState = maskItemState?.ToLegacyState() ?? new byte[0];
					glassesState = glassesItemState?.ToLegacyState() ?? new byte[0];

					thirdClothes.apply();
					UpdateStatModifiers();

					return;
				}
			}

			thirdClothes.shirtAsset = null;
			shirtQuality = 0;
			thirdClothes.pantsAsset = null;
			pantsQuality = 0;
			thirdClothes.hatAsset = null;
			hatQuality = 0;
			thirdClothes.backpackAsset = null;
			backpackQuality = 0;
			thirdClothes.vestAsset = null;
			vestQuality = 0;
			thirdClothes.maskAsset = null;
			maskQuality = 0;
			thirdClothes.glassesAsset = null;
			glassesQuality = 0;
			shirtState = new byte[0];
			pantsState = new byte[0];
			hatState = new byte[0];
			backpackState = new byte[0];
			vestState = new byte[0];
			maskState = new byte[0];
			glassesState = new byte[0];
			shirtItemState = null;
			pantsItemState = null;
			hatItemState = null;
			backpackItemState = null;
			vestItemState = null;
			maskItemState = null;
			glassesItemState = null;

			thirdClothes.apply();
			UpdateStatModifiers();
		}

		public void save()
		{
			if (!wasLoadCalled)
				return;

			bool loseClothes = player.life.wasPvPDeath ? Provider.modeConfigData.Players.Lose_Clothes_PvP : Provider.modeConfigData.Players.Lose_Clothes_PvE;

			if ((player.life.isDead && loseClothes) || thirdClothes == null)
			{
				if (PlayerSavedata.fileExists(channel.owner.playerID, "/Player/Clothing.dat"))
				{
					PlayerSavedata.deleteFile(channel.owner.playerID, "/Player/Clothing.dat");
				}
			}
			else
			{
				River river = PlayerSavedata.openRiver(channel.owner.playerID, "/Player/Clothing.dat", false);
				river.writeByte(SAVEDATA_VERSION_NEWEST);

				river.writeGUID(thirdClothes.shirtGuid);
				river.writeByte(shirtQuality);
				river.writeGUID(thirdClothes.pantsGuid);
				river.writeByte(pantsQuality);
				river.writeGUID(thirdClothes.hatGuid);
				river.writeByte(hatQuality);
				river.writeGUID(thirdClothes.backpackGuid);
				river.writeByte(backpackQuality);
				river.writeGUID(thirdClothes.vestGuid);
				river.writeByte(vestQuality);
				river.writeGUID(thirdClothes.maskGuid);
				river.writeByte(maskQuality);
				river.writeGUID(thirdClothes.glassesGuid);
				river.writeByte(glassesQuality);

				river.writeBoolean(isVisual);
				river.writeBoolean(isSkinned);
				river.writeBoolean(isMythic);

				river.WriteItemState(shirtItemState);
				river.WriteItemState(pantsItemState);
				river.WriteItemState(hatItemState);
				river.WriteItemState(backpackItemState);
				river.WriteItemState(vestItemState);
				river.WriteItemState(maskItemState);
				river.WriteItemState(glassesItemState);

				river.closeRiver();
			}
		}

		// Jdance 2026-10-2026: Remove or move later.
		private static IItemState CreateItemStateFromLegacy(ItemAsset asset, byte[] legacyState)
		{
			IItemState itemState = asset?.GetState();
			if (legacyState != null)
				itemState?.FromLegacyState(legacyState);
			return itemState;
		}

		internal float movementSpeedMultiplier = 1.0f;
		internal float fallingDamageMultiplier = 1.0f;
		internal bool preventsFallingBrokenBones = false;

		private void UpdateStatModifiers()
		{
			movementSpeedMultiplier = 1.0f;
			fallingDamageMultiplier = 1.0f;
			preventsFallingBrokenBones = false;

			if (thirdClothes != null)
			{
				movementSpeedMultiplier *= thirdClothes.shirtAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.pantsAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.hatAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.backpackAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.vestAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.maskAsset?.movementSpeedMultiplier ?? 1.0f;
				movementSpeedMultiplier *= thirdClothes.glassesAsset?.movementSpeedMultiplier ?? 1.0f;

				fallingDamageMultiplier *= thirdClothes.shirtAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.pantsAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.hatAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.backpackAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.vestAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.maskAsset?.fallingDamageMultiplier ?? 1.0f;
				fallingDamageMultiplier *= thirdClothes.glassesAsset?.fallingDamageMultiplier ?? 1.0f;

				preventsFallingBrokenBones |= thirdClothes.shirtAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.pantsAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.hatAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.backpackAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.vestAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.maskAsset?.preventsFallingBrokenBones ?? false;
				preventsFallingBrokenBones |= thirdClothes.glassesAsset?.preventsFallingBrokenBones ?? false;
			}
		}
	}
}
