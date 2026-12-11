////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Buffers.Binary;

namespace SDG.Unturned
{
	public sealed class MannequinState : IItemState
	{
		public CSteamID owner;
		public CSteamID group;
		public int cosmeticShirt, cosmeticPants, cosmeticHat, cosmeticBackpack, cosmeticVest, cosmeticMask, cosmeticGlasses;
		public AssetReference<ItemShirtAsset> shirtRef;
		public AssetReference<ItemPantsAsset> pantsRef;
		public AssetReference<ItemHatAsset> hatRef;
		public AssetReference<ItemBackpackAsset> backpackRef;
		public AssetReference<ItemVestAsset> vestRef;
		public AssetReference<ItemMaskAsset> maskRef;
		public AssetReference<ItemGlassesAsset> glassesRef;
		public GlassesState glassesState = new GlassesState();
		public byte shirtQuality, pantsQuality, hatQuality, backpackQuality, vestQuality, maskQuality, glassesQuality;
		public byte pose;

		public void Write(NetPakWriter writer)
		{
			writer.WriteSteamID(owner);
			writer.WriteSteamID(group);

			writer.WriteInt32(cosmeticShirt);
			writer.WriteInt32(cosmeticPants);
			writer.WriteInt32(cosmeticHat);
			writer.WriteInt32(cosmeticBackpack);
			writer.WriteInt32(cosmeticVest);
			writer.WriteInt32(cosmeticMask);
			writer.WriteInt32(cosmeticGlasses);

			writer.WriteAssetReference(shirtRef);
			writer.WriteAssetReference(pantsRef);
			writer.WriteAssetReference(hatRef);
			writer.WriteAssetReference(backpackRef);
			writer.WriteAssetReference(vestRef);
			writer.WriteAssetReference(maskRef);
			writer.WriteAssetReference(glassesRef);
			(glassesState ?? new GlassesState()).Write(writer);

			writer.WriteUInt8(shirtQuality);
			writer.WriteUInt8(pantsQuality);
			writer.WriteUInt8(hatQuality);
			writer.WriteUInt8(backpackQuality);
			writer.WriteUInt8(vestQuality);
			writer.WriteUInt8(maskQuality);
			writer.WriteUInt8(glassesQuality);
			writer.WriteUInt8(pose);
		}

		public bool Read(NetPakReader reader)
		{
			bool success = reader.ReadSteamID(out owner);
			success &= reader.ReadSteamID(out group);

			success &= reader.ReadInt32(out cosmeticShirt);
			success &= reader.ReadInt32(out cosmeticPants);
			success &= reader.ReadInt32(out cosmeticHat);
			success &= reader.ReadInt32(out cosmeticBackpack);
			success &= reader.ReadInt32(out cosmeticVest);
			success &= reader.ReadInt32(out cosmeticMask);
			success &= reader.ReadInt32(out cosmeticGlasses);

			success &= reader.ReadAssetReference(out shirtRef);
			success &= reader.ReadAssetReference(out pantsRef);
			success &= reader.ReadAssetReference(out hatRef);
			success &= reader.ReadAssetReference(out backpackRef);
			success &= reader.ReadAssetReference(out vestRef);
			success &= reader.ReadAssetReference(out maskRef);
			success &= reader.ReadAssetReference(out glassesRef);
			glassesState = new GlassesState();
			success &= glassesState.Read(reader);

			success &= reader.ReadUInt8(out shirtQuality);
			success &= reader.ReadUInt8(out pantsQuality);
			success &= reader.ReadUInt8(out hatQuality);
			success &= reader.ReadUInt8(out backpackQuality);
			success &= reader.ReadUInt8(out vestQuality);
			success &= reader.ReadUInt8(out maskQuality);
			success &= reader.ReadUInt8(out glassesQuality);
			success &= reader.ReadUInt8(out pose);

			return success;
		}

		private const byte SAVEDATA_VERSION_INITIAL = 1;
		private const byte SAVEDATA_VERSION_NEWEST = SAVEDATA_VERSION_INITIAL;

		public void Write(River river)
		{
			river.writeByte(SAVEDATA_VERSION_NEWEST);
			river.writeSteamID(owner);
			river.writeSteamID(group);

			river.writeInt32(cosmeticShirt);
			river.writeInt32(cosmeticPants);
			river.writeInt32(cosmeticHat);
			river.writeInt32(cosmeticBackpack);
			river.writeInt32(cosmeticVest);
			river.writeInt32(cosmeticMask);
			river.writeInt32(cosmeticGlasses);

			river.writeGUID(shirtRef.GUID);
			river.writeByte(shirtQuality);
			river.writeGUID(pantsRef.GUID);
			river.writeByte(pantsQuality);
			river.writeGUID(hatRef.GUID);
			river.writeByte(hatQuality);
			river.writeGUID(backpackRef.GUID);
			river.writeByte(backpackQuality);
			river.writeGUID(vestRef.GUID);
			river.writeByte(vestQuality);
			river.writeGUID(maskRef.GUID);
			river.writeByte(maskQuality);
			river.writeGUID(glassesRef.GUID);
			river.writeByte(glassesQuality);

			(glassesState ?? new GlassesState()).Write(river);
			river.writeByte(pose);
		}

		public void Read(River river)
		{
			byte version = river.readByte();
			owner = river.readSteamID();
			group = river.readSteamID();

			cosmeticShirt = river.readInt32();
			cosmeticPants = river.readInt32();
			cosmeticHat = river.readInt32();
			cosmeticBackpack = river.readInt32();
			cosmeticVest = river.readInt32();
			cosmeticMask = river.readInt32();
			cosmeticGlasses = river.readInt32();

			shirtRef = new AssetReference<ItemShirtAsset>(river.readGUID());
			shirtQuality = river.readByte();
			pantsRef = new AssetReference<ItemPantsAsset>(river.readGUID());
			pantsQuality = river.readByte();
			hatRef = new AssetReference<ItemHatAsset>(river.readGUID());
			hatQuality = river.readByte();
			backpackRef = new AssetReference<ItemBackpackAsset>(river.readGUID());
			backpackQuality = river.readByte();
			vestRef = new AssetReference<ItemVestAsset>(river.readGUID());
			vestQuality = river.readByte();
			maskRef = new AssetReference<ItemMaskAsset>(river.readGUID());
			maskQuality = river.readByte();
			glassesRef = new AssetReference<ItemGlassesAsset>(river.readGUID());
			glassesQuality = river.readByte();

			glassesState = new GlassesState();
			glassesState.Read(river);
			pose = river.readByte();
		}

		public byte[] ToLegacyState()
		{
			ItemGlassesAsset glassesAsset = glassesRef.Find();
			bool hasGlassesState = glassesAsset != null && glassesAsset.vision != ELightingVision.NONE;

			byte[] state = new byte[hasGlassesState ? 74 : 73];
			Span<byte> span = state;
			ItemStateLegacyUtil.WriteSteamID(span, owner);
			ItemStateLegacyUtil.WriteSteamID(span[8..], group);

			BinaryPrimitives.WriteInt32LittleEndian(span[16..], cosmeticShirt);
			BinaryPrimitives.WriteInt32LittleEndian(span[20..], cosmeticPants);
			BinaryPrimitives.WriteInt32LittleEndian(span[24..], cosmeticHat);
			BinaryPrimitives.WriteInt32LittleEndian(span[28..], cosmeticBackpack);
			BinaryPrimitives.WriteInt32LittleEndian(span[32..], cosmeticVest);
			BinaryPrimitives.WriteInt32LittleEndian(span[36..], cosmeticMask);
			BinaryPrimitives.WriteInt32LittleEndian(span[40..], cosmeticGlasses);

			ItemStateLegacyUtil.WriteItemId(span[44..], shirtRef);
			span[46] = shirtQuality;
			ItemStateLegacyUtil.WriteItemId(span[47..], pantsRef);
			span[49] = pantsQuality;
			ItemStateLegacyUtil.WriteItemId(span[50..], hatRef);
			span[52] = hatQuality;
			ItemStateLegacyUtil.WriteItemId(span[53..], backpackRef);
			span[55] = backpackQuality;
			ItemStateLegacyUtil.WriteItemId(span[56..], vestRef);
			span[58] = vestQuality;
			ItemStateLegacyUtil.WriteItemId(span[59..], maskRef);
			span[61] = maskQuality;
			ItemStateLegacyUtil.WriteItemId(span[62..], glassesRef);
			span[64] = glassesQuality;

			if (hasGlassesState)
			{
				span[71] = 1;
				span[72] = ItemStateLegacyUtil.ToByte(glassesState != null && glassesState.visionEnabled);
			}

			span[^1] = pose;
			return state;
		}

		public bool FromLegacyState(ReadOnlySpan<byte> state)
		{
			if (state.Length < 65)
			{
				return false;
			}

			owner = ItemStateLegacyUtil.ReadSteamID(state);
			group = ItemStateLegacyUtil.ReadSteamID(state[8..]);

			cosmeticShirt = BinaryPrimitives.ReadInt32LittleEndian(state[16..]);
			cosmeticPants = BinaryPrimitives.ReadInt32LittleEndian(state[20..]);
			cosmeticHat = BinaryPrimitives.ReadInt32LittleEndian(state[24..]);
			cosmeticBackpack = BinaryPrimitives.ReadInt32LittleEndian(state[28..]);
			cosmeticVest = BinaryPrimitives.ReadInt32LittleEndian(state[32..]);
			cosmeticMask = BinaryPrimitives.ReadInt32LittleEndian(state[36..]);
			cosmeticGlasses = BinaryPrimitives.ReadInt32LittleEndian(state[40..]);

			shirtRef = ItemStateLegacyUtil.ReadItemId<ItemShirtAsset>(state[44..]);
			shirtQuality = state[46];
			pantsRef = ItemStateLegacyUtil.ReadItemId<ItemPantsAsset>(state[47..]);
			pantsQuality = state[49];
			hatRef = ItemStateLegacyUtil.ReadItemId<ItemHatAsset>(state[50..]);
			hatQuality = state[52];
			backpackRef = ItemStateLegacyUtil.ReadItemId<ItemBackpackAsset>(state[53..]);
			backpackQuality = state[55];
			vestRef = ItemStateLegacyUtil.ReadItemId<ItemVestAsset>(state[56..]);
			vestQuality = state[58];
			maskRef = ItemStateLegacyUtil.ReadItemId<ItemMaskAsset>(state[59..]);
			maskQuality = state[61];
			glassesRef = ItemStateLegacyUtil.ReadItemId<ItemGlassesAsset>(state[62..]);
			glassesQuality = state[64];

			glassesState = new GlassesState();
			ReadOnlySpan<byte> remaining = state[65..];
			for (int index = 0; index < 7; ++index)
			{
				if (!ItemStateLegacyUtil.TryReadBytes(ref remaining, out ReadOnlySpan<byte> clothingState))
				{
					return false;
				}

				if (index == 6)
				{
					glassesState.FromLegacyState(clothingState);
				}
			}

			if (remaining.IsEmpty)
			{
				return false;
			}

			pose = remaining[0];
			return true;
		}
	}
}
