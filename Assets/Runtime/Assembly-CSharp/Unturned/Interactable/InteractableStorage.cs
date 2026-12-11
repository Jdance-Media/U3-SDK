////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.Provider;
using Steamworks;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

namespace SDG.Unturned
{
	public interface IManualOnDestroy
	{
		void ManualOnDestroy();
	}

	public class InteractableStorage : Interactable, IManualOnDestroy, IBarricadePlacedHandler
	{
		private CSteamID _owner;
		public CSteamID owner => _owner;

		private CSteamID _group;
		public CSteamID group => _group;

		private Items _items;
		public Items items => _items;

		private Transform gunLargeTransform;
		private Transform gunSmallTransform;
		private Transform meleeTransform;
		private Transform itemTransform;
		protected Transform displayModel;
		protected ItemAsset displayAsset;

		public Item displayItem;

		[Obsolete("Marked for removal. Use GetDisplaySkinAsset.")]
		public ushort displaySkin;

		public SkinAsset GetDisplaySkinAsset() => displaySkinAsset;
		internal SkinAsset displaySkinAsset;

		[Obsolete("Marked for removal. Use GetDisplayMythicAsset.")]
		public ushort displayMythic;

		public MythicAsset GetDisplayMythicAsset() => displayMythicAsset;
		internal MythicAsset displayMythicAsset;
		public string displayTags = string.Empty;
		public string displayDynamicProps = string.Empty;

		private Quaternion displayRotation;

		public byte rot_comp;
		public byte rot_x;
		public byte rot_y;
		public byte rot_z;

		public bool isOpen;
		public Player opener;

		private bool isLocked;

		private bool _isDisplay;
		public bool isDisplay => _isDisplay;

		public bool despawnWhenDestroyed;

		/// <summary>
		/// If player gets too far away from this storage while using it, should we close out?
		/// False by default for trunk storage because player is inside vehicle.
		/// Plugins needed to be able to set this to false for "virtual storage" plugins,
		/// so we default to false and set to true if asset enables it.
		/// </summary>
		public bool shouldCloseWhenOutsideRange = false;

		private bool canPlayersOpen = true;

		protected bool getDisplayStatTrackerValue(out EStatTrackerType type, out int kills)
		{
			DynamicEconDetails details = new DynamicEconDetails(displayTags, displayDynamicProps);
			return details.getStatTrackerValue(out type, out kills);
		}

		private void onStateUpdated()
		{
			if (isDisplay)
			{
				updateDisplay();

				if (Dedicator.IsDedicatedServer)
				{
					BarricadeManager.SendStorageDisplay(transform, displayItem, GetDisplaySkinAsset(), GetDisplayMythicAsset(), displayTags, displayDynamicProps);
				}

				refreshDisplay();
			}

			rebuildState();
		}

		public delegate void RebuiltStateHandler(InteractableStorage storage, byte[] state, int size);
		public RebuiltStateHandler onStateRebuilt;

		private StorageState GetStorageState()
		{
			StorageState storageState = new StorageState();
			storageState.owner = owner;
			storageState.group = group;
			storageState.items = items;

			storageState.isDisplay = isDisplay;
			storageState.displaySkinRef = displaySkinAsset.ToReference();
			storageState.displayMythicRef = displayMythicAsset.ToReference();
			storageState.displayItemTags = displayTags;
			storageState.displayDynamicItemProps = displayDynamicProps;
			storageState.rotation = rot_comp;
			return storageState;
		}

		internal StorageState GetClientStorageState()
		{
			StorageState storageState = new StorageState();
			storageState.owner = owner;
			storageState.group = group;

			storageState.isDisplay = isDisplay;
			if (isDisplay)
			{
				if (displayItem != null)
				{
					storageState.items = new Items(PlayerInventory.STORAGE);
					storageState.items.loadItem(0, 0, 0, displayItem);
				}

				storageState.displaySkinRef = displaySkinAsset.ToReference();
				storageState.displayMythicRef = displayMythicAsset.ToReference();
				storageState.displayItemTags = displayTags;
				storageState.displayDynamicItemProps = displayDynamicProps;
				storageState.rotation = rot_comp;
			}

			return storageState;
		}

		public void rebuildState()
		{
			if (items == null)
			{
				return;
			}

			StorageState storageState = GetStorageState();
			if (onStateRebuilt == null)
			{
				// Default implementation, saves state.
				BarricadeManager.UpdateState(transform, storageState);
			}
			else
			{
				// Plugin implementation for virtual storage to hook state.
				// Vanilla code does not use this.
				byte[] state = storageState.ToLegacyState();
				onStateRebuilt(this, state, state.Length);
			}
		}

		private void updateDisplay()
		{
			if (items != null && items.getItemCount() > 0)
			{
				if (displayItem == null || items.getItem(0).item != displayItem)
				{
					if (displayItem != null)
					{
						displaySkinAsset = null;
						displayMythicAsset = null;
						displaySkin = 0;
						displayMythic = 0;
						displayTags = string.Empty;
						displayDynamicProps = string.Empty;
					}

					displayItem = items.getItem(0).item;

					if (opener != null)
					{
						ItemAsset displayItemAsset = displayItem.GetAsset();
						bool isSharedSkin = displayItemAsset != null && !displayItemAsset.sharedSkinLookupRef.IsReferenceTo(displayItemAsset);
						ItemAsset lookupAsset = isSharedSkin ? displayItemAsset.sharedSkinLookupRef.Get<ItemAsset>() : displayItem.GetAsset();

						int item;
						if (opener.channel.owner.GetItemSkinItemDefID(lookupAsset, out item))
						{
							if (!isSharedSkin || displayItemAsset.SharedSkinShouldApplyVisuals)
							{
								displaySkinAsset = Provider.provider.economyService.GetInventorySkinAsset(item);
								displaySkin = displaySkinAsset?.id ?? 0;
							}
							else
							{
								displaySkinAsset = null;
								displaySkin = 0;
							}
							displayMythicAsset = Provider.provider.economyService.GetInventoryMythicAsset(item);
							displayMythic = displayMythicAsset?.id ?? 0;
							if (displayMythicAsset == null)
							{
								displayMythicAsset = opener.channel.owner.GetParticleEffectAssetForItemDef(item);
								displayMythic = displayMythicAsset?.id ?? 0;
							}
							opener.channel.owner.getTagsAndDynamicPropsForItem(item, out displayTags, out displayDynamicProps);
						}
					}
				}
			}
			else
			{
				displayItem = null;
				displaySkin = 0;
				displayMythic = 0;
				displaySkinAsset = null;
				displayMythicAsset = null;
				displayTags = string.Empty;
				displayDynamicProps = string.Empty;
			}
		}

		[Obsolete("Marked for removal. Use version that takes assets.")]
		public void setDisplay(ushort id, byte quality, byte[] state, ushort skin, ushort mythic, string tags, string dynamicProps)
		{
			ItemAsset itemAsset = Assets.find(EAssetType.ITEM, id) as ItemAsset;
			IItemState itemState = itemAsset?.GetState();
			if (state != null)
				itemState?.FromLegacyState(state);
			SetDisplay(itemAsset, quality, itemState, Assets.find(EAssetType.SKIN, skin) as SkinAsset, Assets.find(EAssetType.MYTHIC, mythic) as MythicAsset, tags, dynamicProps);
		}

		public void SetDisplay(ItemAsset itemAsset, byte quality, IItemState state, SkinAsset skinAsset, MythicAsset mythicAsset, string tags, string dynamicProps)
		{
			if (itemAsset == null)
			{
				displayItem = null;
			}
			else
			{
				displayItem = new Item(itemAsset, 0, quality, state);
			}

			displaySkinAsset = skinAsset;
			displaySkin = skinAsset?.id ?? 0;
			displayMythicAsset = mythicAsset;
			displayMythic = mythicAsset?.id ?? 0;
			displayTags = tags;
			displayDynamicProps = dynamicProps;

			refreshDisplay();
		}

		public byte getRotation(byte rot_x, byte rot_y, byte rot_z)
		{
			byte rotComp = (byte) ((rot_x << 4) | (rot_y << 2) | rot_z);
			return rotComp;
		}

		public void applyRotation(byte rotComp)
		{
			rot_comp = rotComp;
			rot_x = (byte) ((rotComp >> 4) & 3);
			rot_y = (byte) ((rotComp >> 2) & 3);
			rot_z = (byte) (rotComp & 3);

			displayRotation = Quaternion.Euler(rot_x * 90, rot_y * 90, rot_z * 90);
		}

		// used by networking, refrheses display
		public void setRotation(byte rotComp)
		{
			applyRotation(rotComp);
			refreshDisplay();
		}

		public virtual void refreshDisplay()
		{
			if (displayModel != null)
			{
				Destroy(displayModel.gameObject);
				displayModel = null;
				displayAsset = null;
			}

			if (displayItem == null)
			{
				return;
			}

			if (gunLargeTransform == null || gunSmallTransform == null || meleeTransform == null || itemTransform == null)
			{
				return;
			}

			displayAsset = displayItem.GetAsset();

			if (displayAsset == null)
			{
				return;
			}

			// Jdance 2026-11-30: Precautionary checks/lookup for the legacy IDs on the offchance that plugins
			// set those fields directly. Asset fields take priority.

			if (displaySkinAsset != null)
			{
				SkinAsset skinAsset = displaySkinAsset;

				if (skinAsset == null)
				{
					return;
				}

				displayModel = ItemTool.GetItem(displayItem.quality, displayItem.itemState, /*viewmodel*/ false, displayAsset, skinAsset, /*shouldDestroyColliders*/ true, null, out _, getDisplayStatTrackerValue);

				if (displayMythicAsset != null)
				{
					ItemTool.ApplyMythicalEffect(displayModel, displayMythicAsset, EEffectType.THIRD);
				}
			}
			else
			{
				displayModel = ItemTool.GetItem(displayItem.quality, displayItem.itemState, /*viewmodel*/ false, displayAsset, null, /*shouldDestroyColliders*/ true, null, out _, getDisplayStatTrackerValue);

				if (displayMythicAsset != null)
				{
					EEffectType effectType = displayAsset.type == EItemType.BACKPACK || displayAsset.type == EItemType.VEST
						? EEffectType.BODY_COSMETIC : EEffectType.HEAD_COSMETIC;
					ItemTool.ApplyMythicalEffect(displayModel, displayMythicAsset, EEffectType.HEAD_COSMETIC);
				}
			}

			if (displayModel == null)
			{
				return;
			}

			if (displayAsset.type == EItemType.GUN)
			{
				if (displayAsset.slot == ESlotType.PRIMARY)
				{
					displayModel.parent = gunLargeTransform;
				}
				else
				{
					displayModel.parent = gunSmallTransform;
				}
			}
			else if (displayAsset.type == EItemType.MELEE)
			{
				displayModel.parent = meleeTransform;
			}
			else
			{
				displayModel.parent = itemTransform;
			}

			displayModel.localPosition = Vector3.zero;
			displayModel.localRotation = displayRotation;
			displayModel.localScale = Vector3.one;

			displayModel.DestroyRigidbody();
		}

		public bool checkRot(CSteamID enemyPlayer, CSteamID enemyGroup)
		{
			if (Provider.isServer && !Dedicator.IsDedicatedServer) // sp, temp, remove this
			{
				return true;
			}

			return !isLocked || enemyPlayer == owner || (group != CSteamID.Nil && enemyGroup == group);
		}

		public bool checkStore(CSteamID enemyPlayer, CSteamID enemyGroup)
		{
			if (Provider.isServer && !Dedicator.IsDedicatedServer) // sp, temp, remove this
			{
				return true;
			}

			return (!isLocked || enemyPlayer == owner || (group != CSteamID.Nil && enemyGroup == group)) && !isOpen;
		}

		public override void updateState(Asset asset, byte[] state)
		{
			StorageState storageState = new StorageState();
			if (Provider.isServer)
			{
				storageState.FromLegacyState(state, BarricadeManager.version);
			}
			else
			{
				Block block = new Block(state);

				storageState.owner = new CSteamID((ulong) block.read(Types.UINT64_TYPE));
				storageState.group = new CSteamID((ulong) block.read(Types.UINT64_TYPE));

				if (state.Length > 16)
				{
					object[] objects = block.read(Types.UINT16_TYPE, Types.BYTE_TYPE, Types.BYTE_ARRAY_TYPE, Types.UINT16_TYPE, Types.UINT16_TYPE, Types.STRING_TYPE, Types.STRING_TYPE, Types.BYTE_TYPE);

					ItemAsset displayItemAsset = Assets.find(EAssetType.ITEM, (ushort) objects[0]) as ItemAsset;
					if (displayItemAsset != null)
					{
						IItemState displayItemState = displayItemAsset.GetState();
						displayItemState?.FromLegacyState((byte[]) objects[2]);
						storageState.items = new Items(PlayerInventory.STORAGE);
						storageState.items.loadItem(0, 0, 0, new Item(displayItemAsset, 0, (byte) objects[1], displayItemState));
					}

					// TODO: Skin and mythics will still need to require legacy IDs for some time, but this isn't of any concern.
					storageState.isDisplay = true;
					storageState.displaySkinRef = (Assets.find(EAssetType.SKIN, (ushort) objects[3]) as SkinAsset).ToReference();
					storageState.displayMythicRef = (Assets.find(EAssetType.MYTHIC, (ushort) objects[4]) as MythicAsset).ToReference();
					storageState.displayItemTags = (string) objects[5];
					storageState.displayDynamicItemProps = (string) objects[6];
					storageState.rotation = (byte) objects[7];
				}
			}

			UpdateState(asset, storageState);
		}

		public override void UpdateState(Asset asset, IItemState state)
		{
			gunLargeTransform = transform.FindChildRecursive("Gun_Large");
			gunSmallTransform = transform.FindChildRecursive("Gun_Small");
			meleeTransform = transform.FindChildRecursive("Melee");
			itemTransform = transform.FindChildRecursive("Item");

			isLocked = ((ItemBarricadeAsset) asset).isLocked;
			_isDisplay = ((ItemStorageAsset) asset).isDisplay;
			shouldCloseWhenOutsideRange = ((ItemStorageAsset) asset).shouldCloseWhenOutsideRange;
			canPlayersOpen = ((ItemStorageAsset) asset).CanPlayersOpen;
			despawnWhenDestroyed = ((ItemStorageAsset) asset).ShouldDeleteContainedItemsOnDestroy;

			StorageState storageState = (StorageState) state;
			_owner = storageState.owner;
			_group = storageState.group;

			if (Provider.isServer)
			{
				_items = new Items(PlayerInventory.STORAGE);
				items.resize(((ItemStorageAsset) asset).storage_x, ((ItemStorageAsset) asset).storage_y);

				if (storageState.items != null)
				{
					for (byte index = 0; index < storageState.items.getItemCount(); index++)
					{
						ItemJar jar = storageState.items.getItem(index);
						if (jar.item.GetAsset() != null)
						{
							items.loadItem(jar.x, jar.y, jar.rot, jar.item);
						}
					}
				}

				if (isDisplay)
				{
					displaySkinAsset = storageState.displaySkinRef.Find();
					displaySkin = displaySkinAsset?.id ?? 0;
					displayMythicAsset = storageState.displayMythicRef.Find();
					displayMythic = displayMythicAsset?.id ?? 0;
					displayTags = storageState.displayItemTags ?? string.Empty;
					displayDynamicProps = storageState.displayDynamicItemProps ?? string.Empty;
					applyRotation(storageState.rotation);
				}

				items.onStateUpdated = onStateUpdated;

				if (isDisplay)
				{
					updateDisplay();

					refreshDisplay();
				}
			}
			else if (isDisplay)
			{
				applyRotation(storageState.rotation);

				if (storageState.items != null && storageState.items.getItemCount() > 0)
				{
					Item item = storageState.items.getItem(0).item;
					SetDisplay(item.GetAsset(), item.quality, item.itemState, storageState.displaySkinRef.Find(), storageState.displayMythicRef.Find(), storageState.displayItemTags, storageState.displayDynamicItemProps);
				}
				else
				{
					SetDisplay(null, 0, null, storageState.displaySkinRef.Find(), storageState.displayMythicRef.Find(), storageState.displayItemTags, storageState.displayDynamicItemProps);
				}
			}
		}

		public override bool checkInteractable()
		{
			return canPlayersOpen;
		}

		public override bool checkUseable()
		{
			return checkStore(Provider.client, Player.LocalPlayer.quests.groupID) && !PlayerUI.window.showCursor;
		}

		public override void use()
		{
			ClientInteract(InputEx.GetKey(ControlsSettings.other));
		}

		public override bool checkHint(out EPlayerMessage message, out string text, out Color color)
		{
			text = "";
			color = Color.white;

			if (checkUseable())
			{
				message = EPlayerMessage.STORAGE;
			}
			else
			{
				message = EPlayerMessage.LOCKED;
			}

			return true;
		}

		private void Start()
		{
			if (!Provider.isServer)
			{
				return;
			}

			if (BarricadeManager.version < 13)
			{
				onStateUpdated();
			}
		}

		public void ManualOnDestroy()
		{
			if (isDisplay)
			{
				SetDisplay(null, 0, null, null, null, string.Empty, string.Empty);
			}

			if (!Provider.isServer)
			{
				return;
			}

			items.onStateUpdated = null;

			if (!despawnWhenDestroyed)
			{
				for (byte index = 0; index < items.getItemCount(); index++)
				{
					ItemJar jar = items.getItem(index);

					ItemManager.dropItem(jar.item, transform.position, false, true, true);
				}
			}

			items.clear();
			_items = null;

			if (isOpen)
			{
				if (opener != null)
				{
					if (opener.inventory.isStoring)
					{
						// closeStorage sets our opener/isOpen, but we also set them just in case.
						opener.inventory.closeStorageAndNotifyClient();
					}

					opener = null;
				}

				isOpen = false;
			}
		}

		public void ClientInteract(bool quickGrab)
		{
			SendInteractRequest.Invoke(GetNetId(), NetTransport.ENetReliability.Unreliable, quickGrab);
		}

		private static readonly ServerInstanceMethod<bool> SendInteractRequest = ServerInstanceMethod<bool>.Get(typeof(InteractableStorage), nameof(ReceiveInteractRequest));
		[SteamCall(ESteamCallValidation.SERVERSIDE, ratelimitHz = 4)]
		public void ReceiveInteractRequest(in ServerInvocationContext context, bool quickGrab)
		{
			Player player = context.GetPlayer();

			if (!canPlayersOpen)
			{
				context.LogWarning("players are not allowed to open this type of storage");
				return;
			}

			if (player == null)
			{
				context.LogWarning("null player");
				return;
			}

			if (player.life.isDead)
			{
				context.LogWarning("player is dead");
				return;
			}

			if (player.inventory.isStoring && player.inventory.isStorageTrunk)
			{
				// Trunk storage takes priority while in vehicle.
				context.LogWarning("already in trunk storage");
				return;
			}

			if (player.animator.gesture == EPlayerGesture.ARREST_START)
			{
				context.LogWarning("under arrest");
				return;
			}

			Vector3 storagePosition = transform.position;
			if ((storagePosition - player.transform.position).sqrMagnitude > 400)
			{
				context.LogWarning("too far away");
				return;
			}

			Vector3 viewPosition = player.look.getEyesPosition();
			bool bHitSomething = Physics.Linecast(viewPosition, storagePosition, RayMasks.BLOCK_BARRICADE_INTERACT_LOS, QueryTriggerInteraction.Ignore);
			if (bHitSomething)
			{
				context.LogWarning("obstructed");
				return;
			}

			// checkStore may fail if player is already using that storage, so we close current storage beforehand.
			if (player.inventory.isStoring)
			{
				player.inventory.closeStorage();
			}

			if (checkStore(player.channel.owner.playerID.steamID, player.quests.groupID))
			{
				bool shouldAllow = true;
				BarricadeManager.onOpenStorageRequested?.Invoke(player.channel.owner.playerID.steamID, this, ref shouldAllow);

				if (!shouldAllow)
				{
					context.LogWarning("rejected by plugin");
					return;
				}

				if (isDisplay && quickGrab)
				{
					if (displayItem != null)
					{
						player.inventory.forceAddItem(displayItem, true);
						displayItem = null;
						displaySkin = 0;
						displaySkinAsset = null;
						displayMythic = 0;
						displayMythicAsset = null;
						displayTags = string.Empty;
						displayDynamicProps = string.Empty;
						items.removeItem(0);
					}
				}
				else
				{
					player.inventory.openStorage(this);
				}
			}
			else
			{
				player.sendMessage(EPlayerMessage.BUSY);
			}
		}

		[Obsolete("Marked for removal. Use SendDisplayAsset.")]
		internal static readonly ClientInstanceMethod<ushort, byte, byte[], ushort, ushort, string, string> SendDisplay
			= ClientInstanceMethod<ushort, byte, byte[], ushort, ushort, string, string>.Get(typeof(InteractableStorage), nameof(ReceiveDisplay));
		[Obsolete("Marked for removal. Use ReceiveDisplayAsset.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveDisplay(ushort id, byte quality, byte[] state, ushort skin, ushort mythic, string tags, string dynamicProps)
		{
			setDisplay(id, quality, state, skin, mythic, tags, dynamicProps);
		}

		internal static readonly ClientInstanceMethod<AssetReference<ItemAsset>, byte, IItemState, AssetReference<SkinAsset>, AssetReference<MythicAsset>, string, string> SendDisplayAsset
			= ClientInstanceMethod<AssetReference<ItemAsset>, byte, IItemState, AssetReference<SkinAsset>, AssetReference<MythicAsset>, string, string>.Get(typeof(InteractableStorage), nameof(ReceiveDisplayAsset));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveDisplayAsset(AssetReference<ItemAsset> itemRef, byte quality, IItemState state, AssetReference<SkinAsset> skinRef, AssetReference<MythicAsset> mythicRef, string tags, string dynamicProps)
		{
			SetDisplay(itemRef.Find(), quality, state, skinRef.Find(), mythicRef.Find(), tags, dynamicProps);
		}

		public void ClientSetDisplayRotation(byte rotComp)
		{
			SendRotDisplayRequest.Invoke(GetNetId(), NetTransport.ENetReliability.Unreliable, rotComp);
		}

		private static readonly ClientInstanceMethod<byte> SendRotDisplay = ClientInstanceMethod<byte>.Get(typeof(InteractableStorage), nameof(ReceiveRotDisplay));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveRotDisplay(byte rotComp)
		{
			setRotation(rotComp);
		}

		private static readonly ServerInstanceMethod<byte> SendRotDisplayRequest = ServerInstanceMethod<byte>.Get(typeof(InteractableStorage), nameof(ReceiveRotDisplayRequest));
		[SteamCall(ESteamCallValidation.SERVERSIDE, ratelimitHz = 2)]
		public void ReceiveRotDisplayRequest(in ServerInvocationContext context, byte rotComp)
		{
			Player player = context.GetPlayer();

			if (player == null)
			{
				return;
			}

			if (player.life.isDead)
			{
				return;
			}

			if ((transform.position - player.transform.position).sqrMagnitude > 400)
			{
				context.LogWarning("too far away");
				return;
			}

			byte x;
			byte y;
			ushort plant;
			BarricadeRegion region;
			if (!BarricadeManager.tryGetRegion(transform, out x, out y, out plant, out region))
			{
				context.LogWarning("invalid region");
				return;
			}

			if (checkRot(player.channel.owner.playerID.steamID, player.quests.groupID) && isDisplay)
			{
				SendRotDisplay.InvokeAndLoopback(GetNetId(), NetTransport.ENetReliability.Reliable, BarricadeManager.GatherRemoteClientConnections(x, y, plant), rotComp);
				rebuildState();
			}
		}

		public void OnBarricadePlaced(BarricadeRegion region, BarricadeDrop barricade)
		{
			if (barricade?.asset is ItemStorageAsset storageAsset)
			{
				storageAsset.AddDefaultContainedItemsToStorage(this);
			}
		}
	}
}
