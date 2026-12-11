////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using SDG.NetTransport;
using Steamworks;
using System;
using UnityEngine;
using UnityEngine.Profiling;

namespace SDG.Unturned
{
	[NetEnum]
	public enum EMannequinUpdateMode
	{
		COSMETICS,
		ADD,
		REMOVE,
		SWAP
	}

	public class InteractableMannequin : Interactable, IManualOnDestroy
	{
		private CSteamID _owner;
		public CSteamID owner => _owner;

		private CSteamID _group;
		public CSteamID group => _group;

		private bool isLocked;

		public byte pose_comp;
		public bool mirror;
		public byte pose;

		public bool isUpdatable => Time.realtimeSinceStartup - updated > 0.5f;

		private float updated;

		private Animation anim;

		public HumanClothes clothes
		{
			get;
			private set;
		}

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

		public int visualShirt => clothes.visualShirt;

		public int visualPants => clothes.visualPants;

		public int visualHat => clothes.visualHat;

		public int visualBackpack => clothes.visualBackpack;

		public int visualVest => clothes.visualVest;

		public int visualMask => clothes.visualMask;

		public int visualGlasses => clothes.visualGlasses;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort shirt => clothes.shirt;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort pants => clothes.pants;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort hat => clothes.hat;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort backpack => clothes.backpack;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort vest => clothes.vest;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort mask => clothes.mask;

		[Obsolete("Marked for removal. Use version that returns an asset.")]
		public ushort glasses => clothes.glasses;

		public ItemShirtAsset shirtAsset => clothes.shirtAsset;

		public ItemPantsAsset pantsAsset => clothes.pantsAsset;

		public ItemHatAsset hatAsset => clothes.hatAsset;

		public ItemBackpackAsset backpackAsset => clothes.backpackAsset;

		public ItemVestAsset vestAsset => clothes.vestAsset;

		public ItemMaskAsset maskAsset => clothes.maskAsset;

		public ItemGlassesAsset glassesAsset => clothes.glassesAsset;

		/// <summary>
		/// Are any players standing on the mannequin?
		/// Used to prevent exploiting pose switches to push through objects.
		/// </summary>
		public bool isObstructedByPlayers()
		{
			// Vanilla mannequin pivots are centered.
			const float halfHeight = 1.0f;
			const float radius = 0.4f;
			Vector3 center = transform.position;
			Vector3 p0 = center + new Vector3(0.0f, -halfHeight + radius, 0.0f);
			Vector3 p1 = center + new Vector3(0.0f, halfHeight - radius, 0.0f);
			int mask = IsChildOfVehicle ? RayMasks.BLOCK_CHAR_HINGE_OVERLAP_ON_VEHICLE : RayMasks.BLOCK_CHAR_HINGE_OVERLAP;
			int numCollisions = Physics.OverlapCapsuleNonAlloc(p0, p1, radius, InteractableDoor.checkColliders, mask, QueryTriggerInteraction.Ignore);
			return numCollisions > 0;
		}

		public bool checkUpdate(CSteamID enemyPlayer, CSteamID enemyGroup)
		{
			if (Provider.isServer && !Dedicator.IsDedicatedServer) // sp, temp, remove this
			{
				return true;
			}

			return !isLocked || enemyPlayer == owner || (group != CSteamID.Nil && enemyGroup == group);
		}

		public byte getComp(bool mirror, byte pose)
		{
			byte mirrorComp = (byte) (mirror ? 1 : 0);
			byte poseComp = (byte) ((mirrorComp << 7) | pose);
			return poseComp;
		}

		public void applyPose(byte poseComp)
		{
			pose_comp = poseComp;
			mirror = ((poseComp >> 7) & 1) == 1;
			pose = (byte) (poseComp & 127);
		}

		// used by networking, refrheses display
		public void setPose(byte poseComp)
		{
			applyPose(poseComp);
			updatePose();
		}

		private MannequinState GetMannequinState()
		{
			MannequinState mannequinState = new MannequinState();
			mannequinState.owner = owner;
			mannequinState.group = group;

			mannequinState.cosmeticShirt = visualShirt;
			mannequinState.cosmeticPants = visualPants;
			mannequinState.cosmeticHat = visualHat;
			mannequinState.cosmeticBackpack = visualBackpack;
			mannequinState.cosmeticVest = visualVest;
			mannequinState.cosmeticMask = visualMask;
			mannequinState.cosmeticGlasses = visualGlasses;

			mannequinState.shirtRef = new AssetReference<ItemShirtAsset>(clothes.shirtGuid);
			mannequinState.shirtQuality = shirtQuality;
			mannequinState.pantsRef = new AssetReference<ItemPantsAsset>(clothes.pantsGuid);
			mannequinState.pantsQuality = pantsQuality;
			mannequinState.hatRef = new AssetReference<ItemHatAsset>(clothes.hatGuid);
			mannequinState.hatQuality = hatQuality;
			mannequinState.backpackRef = new AssetReference<ItemBackpackAsset>(clothes.backpackGuid);
			mannequinState.backpackQuality = backpackQuality;
			mannequinState.vestRef = new AssetReference<ItemVestAsset>(clothes.vestGuid);
			mannequinState.vestQuality = vestQuality;
			mannequinState.maskRef = new AssetReference<ItemMaskAsset>(clothes.maskGuid);
			mannequinState.maskQuality = maskQuality;
			mannequinState.glassesRef = new AssetReference<ItemGlassesAsset>(clothes.glassesGuid);
			mannequinState.glassesQuality = glassesQuality;

			if (glassesItemState is GlassesState glassesStateValue)
			{
				mannequinState.glassesState = glassesStateValue;
			}

			mannequinState.pose = pose_comp;
			return mannequinState;
		}

		public void rebuildState()
		{
			BarricadeManager.UpdateState(transform, GetMannequinState());

			updated = Time.realtimeSinceStartup;
		}

		public void updateVisuals(int newVisualShirt, int newVisualPants, int newVisualHat, int newVisualBackpack, int newVisualVest, int newVisualMask, int newVisualGlasses)
		{
			clothes.visualShirt = newVisualShirt;
			clothes.visualPants = newVisualPants;
			clothes.visualHat = newVisualHat;
			clothes.visualBackpack = newVisualBackpack;
			clothes.visualVest = newVisualVest;
			clothes.visualMask = newVisualMask;
			clothes.visualGlasses = newVisualGlasses;
		}

		public void clearVisuals()
		{
			updateVisuals(0, 0, 0, 0, 0, 0, 0);
		}

		[Obsolete("Marked for removal. Use version that has asset parameters (UpdateClothes).")]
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

		private static IItemState CreateItemStateFromLegacy(ItemAsset asset, byte[] legacyState)
		{
			IItemState itemState = asset?.GetState();
			if (legacyState != null)
				itemState?.FromLegacyState(legacyState);
			return itemState;
		}

		public void UpdateClothes(ItemShirtAsset newShirt, byte newShirtQuality, IItemState newShirtState,
			ItemPantsAsset newPants, byte newPantsQuality, IItemState newPantsState,
			ItemHatAsset newHat, byte newHatQuality, IItemState newHatState,
			ItemBackpackAsset newBackpack, byte newBackpackQuality, IItemState newBackpackState,
			ItemVestAsset newVest, byte newVestQuality, IItemState newVestState,
			ItemMaskAsset newMask, byte newMaskQuality, IItemState newMaskState,
			ItemGlassesAsset newGlasses, byte newGlassesQuality, IItemState newGlassesState)
		{
			clothes.shirtAsset = newShirt;
			shirtQuality = newShirtQuality;
			shirtItemState = newShirtState;
			shirtState = newShirtState?.ToLegacyState() ?? new byte[0];
			clothes.pantsAsset = newPants;
			pantsQuality = newPantsQuality;
			pantsItemState = newPantsState;
			pantsState = newPantsState?.ToLegacyState() ?? new byte[0];
			clothes.hatAsset = newHat;
			hatQuality = newHatQuality;
			hatItemState = newHatState;
			hatState = newHatState?.ToLegacyState() ?? new byte[0];
			clothes.backpackAsset = newBackpack;
			backpackQuality = newBackpackQuality;
			backpackItemState = newBackpackState;
			backpackState = newBackpackState?.ToLegacyState() ?? new byte[0];
			clothes.vestAsset = newVest;
			vestQuality = newVestQuality;
			vestItemState = newVestState;
			vestState = newVestState?.ToLegacyState() ?? new byte[0];
			clothes.maskAsset = newMask;
			maskQuality = newMaskQuality;
			maskItemState = newMaskState;
			maskState = newMaskState?.ToLegacyState() ?? new byte[0];
			clothes.glassesAsset = newGlasses;
			glassesQuality = newGlassesQuality;
			glassesItemState = newGlassesState;
			glassesState = newGlassesState?.ToLegacyState() ?? new byte[0];
		}

		public void dropClothes()
		{
			if (shirtAsset != null)
			{
				ItemManager.dropItem(new Item(shirtAsset, 1, shirtQuality, shirtItemState), transform.position, false, true, true);
			}

			if (pantsAsset != null)
			{
				ItemManager.dropItem(new Item(pantsAsset, 1, pantsQuality, pantsItemState), transform.position, false, true, true);
			}

			if (hatAsset != null)
			{
				ItemManager.dropItem(new Item(hatAsset, 1, hatQuality, hatItemState), transform.position, false, true, true);
			}

			if (backpackAsset != null)
			{
				ItemManager.dropItem(new Item(backpackAsset, 1, backpackQuality, backpackItemState), transform.position, false, true, true);
			}

			if (vestAsset != null)
			{
				ItemManager.dropItem(new Item(vestAsset, 1, vestQuality, vestItemState), transform.position, false, true, true);
			}

			if (maskAsset != null)
			{
				ItemManager.dropItem(new Item(maskAsset, 1, maskQuality, maskItemState), transform.position, false, true, true);
			}

			if (glassesAsset != null)
			{
				ItemManager.dropItem(new Item(glassesAsset, 1, glassesQuality, glassesItemState), transform.position, false, true, true);
			}

			clearClothes();
		}

		public void clearClothes()
		{
			UpdateClothes(null, 0, null, null, 0, null, null, 0, null, null, 0, null, null, 0, null, null, 0, null, null, 0, null);
		}

		public void updatePose()
		{
			string clip;
			switch (pose)
			{
				case 0:
					clip = "T";
					break;
				case 1:
					clip = "Classic";
					break;
				case 2:
					clip = "Lie";
					break;
				default:
					return;
			}

			if (anim != null)
			{
				anim.transform.localScale = new Vector3(mirror ? -1 : 1, 1, 1);
				anim.Play(clip);
			}
		}

		public void updateState(byte[] state)
		{
			Profiler.BeginSample("InteractableMannequin.ParseBytes");
			MannequinState mannequinState = new MannequinState();
			mannequinState.FromLegacyState(state);
			Profiler.EndSample();

			UpdateState(mannequinState);
		}

		public void UpdateState(MannequinState state)
		{
			_owner = state.owner;
			_group = state.group;

			clothes.skin = new Color32(210, 210, 210, 255);
			clothes.color = clothes.skin; // Hair color. Needed for hats with hair meshes.
			clothes.BeardColor = clothes.skin;

			clothes.visualShirt = state.cosmeticShirt;
			clothes.visualPants = state.cosmeticPants;
			clothes.visualHat = state.cosmeticHat;
			clothes.visualBackpack = state.cosmeticBackpack;
			clothes.visualVest = state.cosmeticVest;
			clothes.visualMask = state.cosmeticMask;
			clothes.visualGlasses = state.cosmeticGlasses;

			clothes.shirtAsset = state.shirtRef.Find();
			shirtQuality = state.shirtQuality;
			clothes.pantsAsset = state.pantsRef.Find();
			pantsQuality = state.pantsQuality;
			clothes.hatAsset = state.hatRef.Find();
			hatQuality = state.hatQuality;
			clothes.backpackAsset = state.backpackRef.Find();
			backpackQuality = state.backpackQuality;
			clothes.vestAsset = state.vestRef.Find();
			vestQuality = state.vestQuality;
			clothes.maskAsset = state.maskRef.Find();
			maskQuality = state.maskQuality;
			clothes.glassesAsset = state.glassesRef.Find();
			glassesQuality = state.glassesQuality;

			shirtItemState = null;
			pantsItemState = null;
			hatItemState = null;
			backpackItemState = null;
			vestItemState = null;
			maskItemState = null;
			if (glassesAsset != null && glassesAsset.vision != ELightingVision.NONE)
			{
				glassesItemState = state.glassesState;
			}
			else
			{
				glassesItemState = null;
			}

			shirtState = shirtItemState?.ToLegacyState() ?? new byte[0];
			pantsState = pantsItemState?.ToLegacyState() ?? new byte[0];
			hatState = hatItemState?.ToLegacyState() ?? new byte[0];
			backpackState = backpackItemState?.ToLegacyState() ?? new byte[0];
			vestState = vestItemState?.ToLegacyState() ?? new byte[0];
			maskState = maskItemState?.ToLegacyState() ?? new byte[0];
			glassesState = glassesItemState?.ToLegacyState() ?? new byte[0];

			Profiler.BeginSample("InteractableMannequin.ApplyClothes");
			clothes.apply();
			Profiler.EndSample();

			setPose(state.pose);
		}

		public override void updateState(Asset asset, byte[] state)
		{
			MannequinState mannequinState = new MannequinState();
			mannequinState.FromLegacyState(state);
			UpdateState(asset, mannequinState);
		}

		public override void UpdateState(Asset asset, IItemState state)
		{
			isLocked = ((ItemBarricadeAsset) asset).isLocked;

			Transform root = transform.Find("Root");
			anim = root.GetComponent<Animation>();
			clothes = root.GetOrAddComponent<HumanClothes>();
			clothes.ShouldHairOverridesUseFallbackColor = true;

			UpdateState((MannequinState) state);
		}

		public override bool checkUseable()
		{
			return checkUpdate(Provider.client, Player.LocalPlayer.quests.groupID) && !PlayerUI.window.showCursor;
		}

		public override void use()
		{
			if (InputEx.GetKey(ControlsSettings.other))
			{
				if (Player.LocalPlayer.equipment.useable is UseableClothing)
				{
					ClientRequestUpdate(EMannequinUpdateMode.ADD);
				}
				else
				{
					ClientRequestUpdate(EMannequinUpdateMode.REMOVE);
				}
			}
			else
			{
				PlayerUI.instance.mannequinUI.open(this);
				PlayerLifeUI.close();
			}
		}

		public override bool checkHint(out EPlayerMessage message, out string text, out Color color)
		{
			if (checkUseable())
			{
				message = EPlayerMessage.USE;
			}
			else
			{
				message = EPlayerMessage.LOCKED;
			}

			text = "";
			color = Color.white;
			return !PlayerUI.window.showCursor;
		}

		public void ManualOnDestroy()
		{
			if (!Provider.isServer)
			{
				return;
			}

			dropClothes();
		}

		internal static readonly ClientInstanceMethod<byte> SendPose = ClientInstanceMethod<byte>.Get(typeof(InteractableMannequin), nameof(ReceivePose));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceivePose(byte poseComp)
		{
			setPose(poseComp);
		}

		internal void ClientSetPose(byte poseComp)
		{
			SendPoseRequest.Invoke(GetNetId(), ENetReliability.Unreliable, poseComp);
		}

		private static readonly ServerInstanceMethod<byte> SendPoseRequest = ServerInstanceMethod<byte>.Get(typeof(InteractableMannequin), nameof(ReceivePoseRequest));
		[SteamCall(ESteamCallValidation.SERVERSIDE, ratelimitHz = 2)]
		public void ReceivePoseRequest(in ServerInvocationContext context, byte poseComp)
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

			if (checkUpdate(player.channel.owner.playerID.steamID, player.quests.groupID))
			{
				if (isObstructedByPlayers())
				{
					context.LogWarning("obstructed by players");
					return;
				}

				byte x;
				byte y;
				ushort plant;
				BarricadeRegion region;
				if (BarricadeManager.tryGetRegion(transform, out x, out y, out plant, out region))
				{
					BarricadeManager.InternalSetMannequinPose(this, x, y, plant, poseComp);
				}
				else
				{
					context.LogWarning("invalid region");
				}
			}
		}

		[Obsolete("Marked for removal. Use SendUpdateV2.")]
		private static readonly ClientInstanceMethod<byte[]> SendUpdate = ClientInstanceMethod<byte[]>.Get(typeof(InteractableMannequin), nameof(ReceiveUpdate));
		[Obsolete("Marked for removal. Use ReceiveUpdateV2.")]
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveUpdate(byte[] state)
		{
			updateState(state);
		}

		private static readonly ClientInstanceMethod<MannequinState> SendUpdateV2 = ClientInstanceMethod<MannequinState>.Get(typeof(InteractableMannequin), nameof(ReceiveUpdateV2));

		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveUpdateV2(MannequinState state)
		{
			if (state == null)
			{
				return;
			}

			UpdateState(state);
		}

		internal void ClientRequestUpdate(EMannequinUpdateMode updateMode)
		{
			SendUpdateRequest.Invoke(GetNetId(), ENetReliability.Unreliable, updateMode);
		}

		private static readonly ServerInstanceMethod<EMannequinUpdateMode> SendUpdateRequest = ServerInstanceMethod<EMannequinUpdateMode>.Get(typeof(InteractableMannequin), nameof(ReceiveUpdateRequest));
		[SteamCall(ESteamCallValidation.SERVERSIDE, ratelimitHz = 2)]
		public void ReceiveUpdateRequest(in ServerInvocationContext context, EMannequinUpdateMode updateMode)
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

			if (player.equipment.isBusy)
			{
				return;
			}

			if (player.equipment.HasValidUseable && !player.equipment.IsEquipAnimationFinished)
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

			if (isUpdatable && checkUpdate(player.channel.owner.playerID.steamID, player.quests.groupID))
			{
				switch (updateMode)
				{
					case EMannequinUpdateMode.COSMETICS:
						updateVisuals(player.clothing.visualShirt, player.clothing.visualPants, player.clothing.visualHat, player.clothing.visualBackpack, player.clothing.visualVest, player.clothing.visualMask, player.clothing.visualGlasses);

						if (shirtAsset != null)
						{
							player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtItemState), false);
						}

						if (pantsAsset != null)
						{
							player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsItemState), false);
						}

						if (hatAsset != null)
						{
							player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatItemState), false);
						}

						if (backpackAsset != null)
						{
							player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackItemState), false);
						}

						if (vestAsset != null)
						{
							player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestItemState), false);
						}

						if (maskAsset != null)
						{
							player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskItemState), false);
						}

						if (glassesAsset != null)
						{
							player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesItemState), false);
						}

						clearClothes();
						break;
					case EMannequinUpdateMode.ADD:
						if (!player.equipment.HasValidUseable || !player.equipment.IsEquipAnimationFinished || player.equipment.isBusy || player.equipment.asset == null || !(player.equipment.useable is UseableClothing))
						{
							return;
						}

						ItemJar item = player.inventory.getItem(player.equipment.equippedPage, player.inventory.getIndex(player.equipment.equippedPage, player.equipment.equipped_x, player.equipment.equipped_y));
						if (item == null || item.item == null)
						{
							return;
						}

						clearVisuals();

						switch (player.equipment.asset.type)
						{
							case EItemType.SHIRT:
								if (shirtAsset != null)
								{
									player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtItemState), false);
								}
								clothes.shirtAsset = item.item.GetAsset() as ItemShirtAsset;
								shirtQuality = item.item.quality;
								shirtItemState = item.item.itemState;
								break;
							case EItemType.PANTS:
								if (pantsAsset != null)
								{
									player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsItemState), false);
								}
								clothes.pantsAsset = item.item.GetAsset<ItemPantsAsset>();
								pantsQuality = item.item.quality;
								pantsItemState = item.item.itemState;
								break;
							case EItemType.HAT:
								if (hatAsset != null)
								{
									player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatItemState), false);
								}
								clothes.hatAsset = item.item.GetAsset<ItemHatAsset>();
								hatQuality = item.item.quality;
								hatItemState = item.item.itemState;
								break;
							case EItemType.BACKPACK:
								if (backpackAsset != null)
								{
									player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackItemState), false);
								}
								clothes.backpackAsset = item.item.GetAsset<ItemBackpackAsset>();
								backpackQuality = item.item.quality;
								backpackItemState = item.item.itemState;
								break;
							case EItemType.VEST:
								if (vestAsset != null)
								{
									player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestItemState), false);
								}
								clothes.vestAsset = item.item.GetAsset<ItemVestAsset>();
								vestQuality = item.item.quality;
								vestItemState = item.item.itemState;
								break;
							case EItemType.MASK:
								if (maskAsset != null)
								{
									player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskItemState), false);
								}
								clothes.maskAsset = item.item.GetAsset<ItemMaskAsset>();
								maskQuality = item.item.quality;
								maskItemState = item.item.itemState;
								break;
							case EItemType.GLASSES:
								if (glassesAsset != null)
								{
									player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesItemState), false);
								}
								clothes.glassesAsset = item.item.GetAsset<ItemGlassesAsset>();
								glassesQuality = item.item.quality;
								glassesItemState = item.item.itemState;
								break;
							default:
								return;
						}

						player.equipment.use();
						break;
					case EMannequinUpdateMode.REMOVE:
						clearVisuals();

						if (shirtAsset != null)
						{
							player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtItemState), true, false);
						}

						if (pantsAsset != null)
						{
							player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsItemState), true, false);
						}

						if (hatAsset != null)
						{
							player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatItemState), true, false);
						}

						if (backpackAsset != null)
						{
							player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackItemState), true, false);
						}

						if (vestAsset != null)
						{
							player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestItemState), true, false);
						}

						if (maskAsset != null)
						{
							player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskItemState), true, false);
						}

						if (glassesAsset != null)
						{
							player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesItemState), true, false);
						}

						clearClothes();
						break;
					case EMannequinUpdateMode.SWAP:
						clearVisuals();

						ItemShirtAsset newShirt = player.clothing.shirtAsset;
						byte newShirtQuality = player.clothing.shirtQuality;
						IItemState newShirtState = player.clothing.shirtItemState;
						ItemPantsAsset newPants = player.clothing.pantsAsset;
						byte newPantsQuality = player.clothing.pantsQuality;
						IItemState newPantsState = player.clothing.pantsItemState;
						ItemHatAsset newHat = player.clothing.hatAsset;
						byte newHatQuality = player.clothing.hatQuality;
						IItemState newHatState = player.clothing.hatItemState;
						ItemBackpackAsset newBackpack = player.clothing.backpackAsset;
						byte newBackpackQuality = player.clothing.backpackQuality;
						IItemState newBackpackState = player.clothing.backpackItemState;
						ItemVestAsset newVest = player.clothing.vestAsset;
						byte newVestQuality = player.clothing.vestQuality;
						IItemState newVestState = player.clothing.vestItemState;
						ItemMaskAsset newMask = player.clothing.maskAsset;
						byte newMaskQuality = player.clothing.maskQuality;
						IItemState newMaskState = player.clothing.maskItemState;
						ItemGlassesAsset newGlasses = player.clothing.glassesAsset;
						byte newGlassesQuality = player.clothing.glassesQuality;
						IItemState newGlassesState = player.clothing.glassesItemState;

						player.clothing.UpdateClothes(shirtAsset, shirtQuality, shirtItemState, pantsAsset, pantsQuality, pantsItemState, hatAsset, hatQuality, hatItemState, backpackAsset, backpackQuality, backpackItemState, vestAsset, vestQuality, vestItemState, maskAsset, maskQuality, maskItemState, glassesAsset, glassesQuality, glassesItemState);
						UpdateClothes(newShirt, newShirtQuality, newShirtState, newPants, newPantsQuality, newPantsState, newHat, newHatQuality, newHatState, newBackpack, newBackpackQuality, newBackpackState, newVest, newVestQuality, newVestState, newMask, newMaskQuality, newMaskState, newGlasses, newGlassesQuality, newGlassesState);
						break;
					default:
						return;
				}

				rebuildState();

				SendUpdateV2.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, BarricadeManager.GatherRemoteClientConnections(x, y, plant), GetMannequinState());

				EffectAsset sleeveEffect = SleeveRef.Find();
				if (sleeveEffect != null)
				{
					TriggerEffectParameters triggerEffectParameters = new TriggerEffectParameters(sleeveEffect);
					triggerEffectParameters.position = transform.position;
					triggerEffectParameters.relevantDistance = EffectManager.SMALL;
					EffectManager.triggerEffect(triggerEffectParameters);
				}
			}
		}

		private static readonly AssetReference<EffectAsset> SleeveRef = new AssetReference<EffectAsset>("704906b407fe4cb9b4a193ab7447d784"); // Clothing sound (9)
	}
}
