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

		public byte[] shirtState;
		public byte[] pantsState;
		public byte[] hatState;
		public byte[] backpackState;
		public byte[] vestState;
		public byte[] maskState;
		public byte[] glassesState;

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

		public void rebuildState()
		{
			Block block = new Block();

			block.write(owner, group);

			block.writeInt32(visualShirt);
			block.writeInt32(visualPants);
			block.writeInt32(visualHat);
			block.writeInt32(visualBackpack);
			block.writeInt32(visualVest);
			block.writeInt32(visualMask);
			block.writeInt32(visualGlasses);

			block.writeUInt16(NetItemIdRegistry.GetId(clothes.shirtAsset).DynamicId);
			block.writeByte(shirtQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.pantsAsset).DynamicId);
			block.writeByte(pantsQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.hatAsset).DynamicId);
			block.writeByte(hatQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.backpackAsset).DynamicId);
			block.writeByte(backpackQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.vestAsset).DynamicId);
			block.writeByte(vestQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.maskAsset).DynamicId);
			block.writeByte(maskQuality);
			block.writeUInt16(NetItemIdRegistry.GetId(clothes.glassesAsset).DynamicId);
			block.writeByte(glassesQuality);

			block.writeByteArray(shirtState);
			block.writeByteArray(pantsState);
			block.writeByteArray(hatState);
			block.writeByteArray(backpackState);
			block.writeByteArray(vestState);
			block.writeByteArray(maskState);
			block.writeByteArray(glassesState);

			block.writeByte(pose_comp);

			int size;
			byte[] state = block.getBytes(out size);
			BarricadeManager.updateState(transform, state, size);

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
			UpdateClothes(Assets.find(EAssetType.ITEM, newShirt) as ItemShirtAsset, newShirtQuality, newShirtState,
				Assets.find(EAssetType.ITEM, newPants) as ItemPantsAsset, newPantsQuality, newPantsState,
				Assets.find(EAssetType.ITEM, newHat) as ItemHatAsset, newHatQuality, newHatState,
				Assets.find(EAssetType.ITEM, newBackpack) as ItemBackpackAsset, newBackpackQuality, newBackpackState,
				Assets.find(EAssetType.ITEM, newVest) as ItemVestAsset, newVestQuality, newVestState,
				Assets.find(EAssetType.ITEM, newMask) as ItemMaskAsset, newMaskQuality, newMaskState,
				Assets.find(EAssetType.ITEM, newGlasses) as ItemGlassesAsset, newGlassesQuality, newGlassesState);
		}

		public void UpdateClothes(ItemShirtAsset newShirt, byte newShirtQuality, byte[] newShirtState,
			ItemPantsAsset newPants, byte newPantsQuality, byte[] newPantsState,
			ItemHatAsset newHat, byte newHatQuality, byte[] newHatState,
			ItemBackpackAsset newBackpack, byte newBackpackQuality, byte[] newBackpackState,
			ItemVestAsset newVest, byte newVestQuality, byte[] newVestState,
			ItemMaskAsset newMask, byte newMaskQuality, byte[] newMaskState,
			ItemGlassesAsset newGlasses, byte newGlassesQuality, byte[] newGlassesState)
		{
			clothes.shirtAsset = newShirt;
			shirtQuality = newShirtQuality;
			shirtState = newShirtState;
			clothes.pantsAsset = newPants;
			pantsQuality = newPantsQuality;
			pantsState = newPantsState;
			clothes.hatAsset = newHat;
			hatQuality = newHatQuality;
			hatState = newHatState;
			clothes.backpackAsset = newBackpack;
			backpackQuality = newBackpackQuality;
			backpackState = newBackpackState;
			clothes.vestAsset = newVest;
			vestQuality = newVestQuality;
			vestState = newVestState;
			clothes.maskAsset = newMask;
			maskQuality = newMaskQuality;
			maskState = newMaskState;
			clothes.glassesAsset = newGlasses;
			glassesQuality = newGlassesQuality;
			glassesState = newGlassesState;
		}

		public void dropClothes()
		{
			if (shirtAsset != null)
			{
				ItemManager.dropItem(new Item(shirtAsset, 1, shirtQuality, shirtState), transform.position, false, true, true);
			}

			if (pantsAsset != null)
			{
				ItemManager.dropItem(new Item(pantsAsset, 1, pantsQuality, pantsState), transform.position, false, true, true);
			}

			if (hatAsset != null)
			{
				ItemManager.dropItem(new Item(hatAsset, 1, hatQuality, hatState), transform.position, false, true, true);
			}

			if (backpackAsset != null)
			{
				ItemManager.dropItem(new Item(backpackAsset, 1, backpackQuality, backpackState), transform.position, false, true, true);
			}

			if (vestAsset != null)
			{
				ItemManager.dropItem(new Item(vestAsset, 1, vestQuality, vestState), transform.position, false, true, true);
			}

			if (maskAsset != null)
			{
				ItemManager.dropItem(new Item(maskAsset, 1, maskQuality, maskState), transform.position, false, true, true);
			}

			if (glassesAsset != null)
			{
				ItemManager.dropItem(new Item(glassesAsset, 1, glassesQuality, glassesState), transform.position, false, true, true);
			}

			clearClothes();
		}

		public void clearClothes()
		{
			UpdateClothes(null, 0, new byte[0], null, 0, new byte[0], null, 0, new byte[0], null, 0, new byte[0], null, 0, new byte[0], null, 0, new byte[0], null, 0, new byte[0]);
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
			Block block = new Block(state);

			_owner = new CSteamID((ulong) block.read(Types.UINT64_TYPE));
			_group = new CSteamID((ulong) block.read(Types.UINT64_TYPE));

			clothes.skin = new Color32(210, 210, 210, 255);
			clothes.color = clothes.skin; // Hair color. Needed for hats with hair meshes.
			clothes.BeardColor = clothes.skin;

			clothes.visualShirt = block.readInt32();
			clothes.visualPants = block.readInt32();
			clothes.visualHat = block.readInt32();
			clothes.visualBackpack = block.readInt32();
			clothes.visualVest = block.readInt32();
			clothes.visualMask = block.readInt32();
			clothes.visualGlasses = block.readInt32();

			clothes.shirtAsset = NetItemIdRegistry.GetAsset<ItemShirtAsset>(new NetItemId(block.readUInt16()));
			shirtQuality = block.readByte();
			clothes.pantsAsset = NetItemIdRegistry.GetAsset<ItemPantsAsset>(new NetItemId(block.readUInt16()));
			pantsQuality = block.readByte();
			clothes.hatAsset = NetItemIdRegistry.GetAsset<ItemHatAsset>(new NetItemId(block.readUInt16()));
			hatQuality = block.readByte();
			clothes.backpackAsset = NetItemIdRegistry.GetAsset<ItemBackpackAsset>(new NetItemId(block.readUInt16()));
			backpackQuality = block.readByte();
			clothes.vestAsset = NetItemIdRegistry.GetAsset<ItemVestAsset>(new NetItemId(block.readUInt16()));
			vestQuality = block.readByte();
			clothes.maskAsset = NetItemIdRegistry.GetAsset<ItemMaskAsset>(new NetItemId(block.readUInt16()));
			maskQuality = block.readByte();
			clothes.glassesAsset = NetItemIdRegistry.GetAsset<ItemGlassesAsset>(new NetItemId(block.readUInt16()));
			glassesQuality = block.readByte();

			shirtState = block.readByteArray();
			pantsState = block.readByteArray();
			hatState = block.readByteArray();
			backpackState = block.readByteArray();
			vestState = block.readByteArray();
			maskState = block.readByteArray();
			glassesState = block.readByteArray();
			Profiler.EndSample();

			Profiler.BeginSample("InteractableMannequin.ApplyClothes");
			clothes.apply();
			Profiler.EndSample();

			setPose(block.readByte());
		}

		public override void updateState(Asset asset, byte[] state)
		{
			isLocked = ((ItemBarricadeAsset) asset).isLocked;

			Transform root = transform.Find("Root");
			anim = root.GetComponent<Animation>();
			clothes = root.GetOrAddComponent<HumanClothes>();
			clothes.ShouldHairOverridesUseFallbackColor = true;

			updateState(state);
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

		private static readonly ClientInstanceMethod<byte[]> SendUpdate = ClientInstanceMethod<byte[]>.Get(typeof(InteractableMannequin), nameof(ReceiveUpdate));
		[SteamCall(ESteamCallValidation.ONLY_FROM_SERVER, deferMode = ENetInvocationDeferMode.Queue)]
		public void ReceiveUpdate(byte[] state)
		{
			updateState(state);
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
							player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtState), false);
						}

						if (pantsAsset != null)
						{
							player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsState), false);
						}

						if (hatAsset != null)
						{
							player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatState), false);
						}

						if (backpackAsset != null)
						{
							player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackState), false);
						}

						if (vestAsset != null)
						{
							player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestState), false);
						}

						if (maskAsset != null)
						{
							player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskState), false);
						}

						if (glassesAsset != null)
						{
							player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesState), false);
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
									player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtState), false);
								}
								clothes.shirtAsset = item.item.GetAsset() as ItemShirtAsset;
								shirtQuality = item.item.quality;
								shirtState = item.item.state;
								break;
							case EItemType.PANTS:
								if (pantsAsset != null)
								{
									player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsState), false);
								}
								clothes.pantsAsset = item.item.GetAsset<ItemPantsAsset>();
								pantsQuality = item.item.quality;
								pantsState = item.item.state;
								break;
							case EItemType.HAT:
								if (hatAsset != null)
								{
									player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatState), false);
								}
								clothes.hatAsset = item.item.GetAsset<ItemHatAsset>();
								hatQuality = item.item.quality;
								hatState = item.item.state;
								break;
							case EItemType.BACKPACK:
								if (backpackAsset != null)
								{
									player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackState), false);
								}
								clothes.backpackAsset = item.item.GetAsset<ItemBackpackAsset>();
								backpackQuality = item.item.quality;
								backpackState = item.item.state;
								break;
							case EItemType.VEST:
								if (vestAsset != null)
								{
									player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestState), false);
								}
								clothes.vestAsset = item.item.GetAsset<ItemVestAsset>();
								vestQuality = item.item.quality;
								vestState = item.item.state;
								break;
							case EItemType.MASK:
								if (maskAsset != null)
								{
									player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskState), false);
								}
								clothes.maskAsset = item.item.GetAsset<ItemMaskAsset>();
								maskQuality = item.item.quality;
								maskState = item.item.state;
								break;
							case EItemType.GLASSES:
								if (glassesAsset != null)
								{
									player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesState), false);
								}
								clothes.glassesAsset = item.item.GetAsset<ItemGlassesAsset>();
								glassesQuality = item.item.quality;
								glassesState = item.item.state;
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
							player.inventory.forceAddItem(new Item(shirtAsset, 1, shirtQuality, shirtState), true, false);
						}

						if (pantsAsset != null)
						{
							player.inventory.forceAddItem(new Item(pantsAsset, 1, pantsQuality, pantsState), true, false);
						}

						if (hatAsset != null)
						{
							player.inventory.forceAddItem(new Item(hatAsset, 1, hatQuality, hatState), true, false);
						}

						if (backpackAsset != null)
						{
							player.inventory.forceAddItem(new Item(backpackAsset, 1, backpackQuality, backpackState), true, false);
						}

						if (vestAsset != null)
						{
							player.inventory.forceAddItem(new Item(vestAsset, 1, vestQuality, vestState), true, false);
						}

						if (maskAsset != null)
						{
							player.inventory.forceAddItem(new Item(maskAsset, 1, maskQuality, maskState), true, false);
						}

						if (glassesAsset != null)
						{
							player.inventory.forceAddItem(new Item(glassesAsset, 1, glassesQuality, glassesState), true, false);
						}

						clearClothes();
						break;
					case EMannequinUpdateMode.SWAP:
						clearVisuals();

						ItemShirtAsset newShirt = player.clothing.shirtAsset;
						byte newShirtQuality = player.clothing.shirtQuality;
						byte[] newShirtState = player.clothing.shirtState;
						ItemPantsAsset newPants = player.clothing.pantsAsset;
						byte newPantsQuality = player.clothing.pantsQuality;
						byte[] newPantsState = player.clothing.pantsState;
						ItemHatAsset newHat = player.clothing.hatAsset;
						byte newHatQuality = player.clothing.hatQuality;
						byte[] newHatState = player.clothing.hatState;
						ItemBackpackAsset newBackpack = player.clothing.backpackAsset;
						byte newBackpackQuality = player.clothing.backpackQuality;
						byte[] newBackpackState = player.clothing.backpackState;
						ItemVestAsset newVest = player.clothing.vestAsset;
						byte newVestQuality = player.clothing.vestQuality;
						byte[] newVestState = player.clothing.vestState;
						ItemMaskAsset newMask = player.clothing.maskAsset;
						byte newMaskQuality = player.clothing.maskQuality;
						byte[] newMaskState = player.clothing.maskState;
						ItemGlassesAsset newGlasses = player.clothing.glassesAsset;
						byte newGlassesQuality = player.clothing.glassesQuality;
						byte[] newGlassesState = player.clothing.glassesState;

						player.clothing.UpdateClothes(shirtAsset, shirtQuality, shirtState, pantsAsset, pantsQuality, pantsState, hatAsset, hatQuality, hatState, backpackAsset, backpackQuality, backpackState, vestAsset, vestQuality, vestState, maskAsset, maskQuality, maskState, glassesAsset, glassesQuality, glassesState);
						UpdateClothes(newShirt, newShirtQuality, newShirtState, newPants, newPantsQuality, newPantsState, newHat, newHatQuality, newHatState, newBackpack, newBackpackQuality, newBackpackState, newVest, newVestQuality, newVestState, newMask, newMaskQuality, newMaskState, newGlasses, newGlassesQuality, newGlassesState);
						break;
					default:
						return;
				}

				rebuildState();

				byte[] newState = region.FindBarricadeByRootFast(transform).serversideData.barricade.state; // todo
				SendUpdate.InvokeAndLoopback(GetNetId(), ENetReliability.Reliable, BarricadeManager.GatherRemoteClientConnections(x, y, plant), newState);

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
