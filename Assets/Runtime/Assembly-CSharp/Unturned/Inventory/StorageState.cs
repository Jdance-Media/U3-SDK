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
using UnityEngine;
using System.Buffers.Binary;

namespace SDG.Unturned
{
	public sealed class StorageState : IItemState
	{
		public CSteamID owner;
		public CSteamID group;

		public Items items;
		public bool isDisplay;
		public AssetReference<SkinAsset> displaySkinRef;
		public AssetReference<MythicAsset> displayMythicRef;
		public string displayItemTags;
		public string displayDynamicItemProps;
		public byte rotation;


		public void Write(NetPakWriter writer)
		{
			writer.WriteSteamID(owner);
			writer.WriteSteamID(group);

			byte count = items != null ? items.getItemCount() : (byte) 0;
			writer.WriteUInt8(count);
			for (byte index = 0; index < count; ++index)
			{
				ItemJar jar = items.getItem(index);
				writer.WriteUInt8(jar.x);
				writer.WriteUInt8(jar.y);
				writer.WriteUInt8(jar.rot);
				writer.WriteItem(jar.item);
			}

			writer.WriteBit(isDisplay);
			if (isDisplay)
			{
				writer.WriteAssetReference(displaySkinRef);
				writer.WriteAssetReference(displayMythicRef);
				writer.WriteString(displayItemTags);
				writer.WriteString(displayDynamicItemProps);
				writer.WriteUInt8(rotation);
			}
		}

		public bool Read(NetPakReader reader)
		{
			bool success = reader.ReadSteamID(out owner);
			success &= reader.ReadSteamID(out group);

			items = new Items(PlayerInventory.STORAGE);
			success &= reader.ReadUInt8(out byte count);
			for (byte index = 0; index < count; ++index)
			{
				success &= reader.ReadUInt8(out byte x);
				success &= reader.ReadUInt8(out byte y);
				success &= reader.ReadUInt8(out byte rot);
				success &= reader.ReadItem(out Item item);
				if (item != null)
				{
					items.loadItem(x, y, rot, item);
				}
			}

			success &= reader.ReadBit(out isDisplay);
			if (isDisplay)
			{
				success &= reader.ReadAssetReference(out displaySkinRef);
				success &= reader.ReadAssetReference(out displayMythicRef);
				success &= reader.ReadString(out displayItemTags);
				success &= reader.ReadString(out displayDynamicItemProps);
				success &= reader.ReadUInt8(out rotation);
			}
			return success;
		}

		private const byte SAVEDATA_VERSION_INITIAL = 1;
		private const byte SAVEDATA_VERSION_NEWEST = SAVEDATA_VERSION_INITIAL;

		public void Write(River river)
		{
			river.writeByte(SAVEDATA_VERSION_NEWEST);
			river.writeSteamID(owner);
			river.writeSteamID(group);

			byte count = items != null ? items.getItemCount() : (byte) 0;
			river.writeByte(count);
			for (byte index = 0; index < count; ++index)
			{
				ItemJar jar = items.getItem(index);
				IItemState itemState = jar.item.itemState;

				river.writeByte(jar.x);
				river.writeByte(jar.y);
				river.writeByte(jar.rot);
				river.writeGUID(jar.item.guid);
				river.writeByte(jar.item.amount);
				river.writeByte(jar.item.quality);
				river.WriteItemState(itemState);
			}

			river.writeBoolean(isDisplay);
			if (isDisplay)
			{
				river.writeGUID(displaySkinRef.GUID);
				river.writeGUID(displayMythicRef.GUID);
				river.writeString(displayItemTags);
				river.writeString(displayDynamicItemProps);
				river.writeByte(rotation);
			}
		}

		public void Read(River river)
		{
			byte version = river.readByte();
			owner = river.readSteamID();
			group = river.readSteamID();

			items = new Items(PlayerInventory.STORAGE);
			byte count = river.readByte();
			for (byte index = 0; index < count; ++index)
			{
				byte x = river.readByte();
				byte y = river.readByte();
				byte rot = river.readByte();
				Guid itemGuid = river.readGUID();
				byte amount = river.readByte();
				byte quality = river.readByte();
				IItemState itemState = river.ReadItemState();

				ItemAsset itemAsset = Assets.find<ItemAsset>(itemGuid);
				if (itemAsset != null)
				{
					items.loadItem(x, y, rot, new Item(itemAsset, amount, quality, itemState));
				}
				else if (itemGuid != Guid.Empty)
				{
					items.loadItem(x, y, rot, new Item(itemGuid, amount, quality, itemState));
				}
			}

			isDisplay = river.readBoolean();
			displaySkinRef = AssetReference<SkinAsset>.invalid;
			displayMythicRef = AssetReference<MythicAsset>.invalid;
			displayItemTags = string.Empty;
			displayDynamicItemProps = string.Empty;
			rotation = 0;
			if (isDisplay)
			{
				displaySkinRef = new AssetReference<SkinAsset>(river.readGUID());
				displayMythicRef = new AssetReference<MythicAsset>(river.readGUID());
				displayItemTags = river.readString();
				displayDynamicItemProps = river.readString();
				rotation = river.readByte();
			}
		}

		public byte[] ToLegacyState()
		{
			byte count = items != null ? items.getItemCount() : (byte) 0;
			byte[][] itemStates = new byte[count][];
			int length = 17;
			for (byte index = 0; index < count; ++index)
			{
				Item item = items.getItem(index).item;
				byte[] itemState = item.itemState?.ToLegacyState() ?? item.state ?? Array.Empty<byte>();
				itemStates[index] = itemState;
				length += 8 + Math.Min(itemState.Length, byte.MaxValue);
			}

			byte[] tagsBytes = ItemStateLegacyUtil.GetStringBytes(displayItemTags);
			byte[] dynamicPropsBytes = ItemStateLegacyUtil.GetStringBytes(displayDynamicItemProps);
			if (isDisplay)
			{
				length += 4 + 1 + tagsBytes.Length + 1 + dynamicPropsBytes.Length + 1;
			}

			byte[] state = new byte[length];
			Span<byte> span = state;
			ItemStateLegacyUtil.WriteSteamID(span, owner);
			ItemStateLegacyUtil.WriteSteamID(span[8..], group);
			span[16] = count;
			span = span[17..];

			for (byte index = 0; index < count; ++index)
			{
				ItemJar jar = items.getItem(index);
				span[0] = jar.x;
				span[1] = jar.y;
				span[2] = jar.rot;
				BinaryPrimitives.WriteUInt16LittleEndian(span[3..], jar.item.GetAsset()?.id ?? (ushort) 0);
				span[5] = jar.item.amount;
				span[6] = jar.item.quality;
				span = span[7..];
				ItemStateLegacyUtil.WriteBytes(ref span, itemStates[index]);
			}

			if (isDisplay)
			{
				BinaryPrimitives.WriteUInt16LittleEndian(span, displaySkinRef.Find()?.id ?? (ushort) 0);
				BinaryPrimitives.WriteUInt16LittleEndian(span[2..], displayMythicRef.Find()?.id ?? (ushort) 0);
				span = span[4..];
				ItemStateLegacyUtil.WriteBytes(ref span, tagsBytes);
				ItemStateLegacyUtil.WriteBytes(ref span, dynamicPropsBytes);
				span[0] = rotation;
			}

			return state;
		}

		public bool FromLegacyState(ReadOnlySpan<byte> state)
		{
			return FromLegacyState(state, byte.MaxValue);
		}

		internal bool FromLegacyState(ReadOnlySpan<byte> state, byte barricadeVersion)
		{
			if (state.Length < 16)
			{
				return false;
			}

			owner = ItemStateLegacyUtil.ReadSteamID(state);
			group = ItemStateLegacyUtil.ReadSteamID(state[8..]);

			items = new Items(PlayerInventory.STORAGE);
			byte count = state.Length > 16 ? state[16] : (byte) 0;
			ReadOnlySpan<byte> remaining = state.Length > 16 ? state[17..] : ReadOnlySpan<byte>.Empty;
			for (byte index = 0; index < count; ++index)
			{
				byte x;
				byte y;
				byte rot;
				if (barricadeVersion > 7)
				{
					if (remaining.Length < 7)
					{
						return false;
					}

					x = remaining[0];
					y = remaining[1];
					rot = remaining[2];
					remaining = remaining[3..];
				}
				else
				{
					if (remaining.Length < 6)
					{
						return false;
					}

					x = remaining[0];
					y = remaining[1];
					rot = 0;
					remaining = remaining[2..];
				}

				ItemAsset itemAsset = Assets.find(EAssetType.ITEM, BinaryPrimitives.ReadUInt16LittleEndian(remaining)) as ItemAsset;
				byte amount = remaining[2];
				byte quality = remaining[3];
				remaining = remaining[4..];
				if (!ItemStateLegacyUtil.TryReadBytes(ref remaining, out ReadOnlySpan<byte> itemStateBytes))
				{
					return false;
				}

				if (itemAsset == null)
				{
					continue;
				}

				IItemState itemState = ItemPakEx.CreateState(itemAsset);
				itemState?.FromLegacyState(itemStateBytes);
				items.loadItem(x, y, rot, new Item(itemAsset, amount, quality, itemState));
			}

			isDisplay = remaining.Length >= 4;
			displaySkinRef = AssetReference<SkinAsset>.invalid;
			displayMythicRef = AssetReference<MythicAsset>.invalid;
			displayItemTags = string.Empty;
			displayDynamicItemProps = string.Empty;
			rotation = 0;
			if (!isDisplay)
			{
				return true;
			}

			if (Assets.find(EAssetType.SKIN, BinaryPrimitives.ReadUInt16LittleEndian(remaining)) is SkinAsset skinAsset)
			{
				displaySkinRef = new AssetReference<SkinAsset>(skinAsset.GUID);
			}

			if (Assets.find(EAssetType.MYTHIC, BinaryPrimitives.ReadUInt16LittleEndian(remaining[2..])) is MythicAsset mythicAsset)
			{
				displayMythicRef = new AssetReference<MythicAsset>(mythicAsset.GUID);
			}

			remaining = remaining[4..];
			if (barricadeVersion > 12)
			{
				if (ItemStateLegacyUtil.TryReadBytes(ref remaining, out ReadOnlySpan<byte> tagsBytes))
				{
					displayItemTags = ItemStateLegacyUtil.GetString(tagsBytes);
				}

				if (ItemStateLegacyUtil.TryReadBytes(ref remaining, out ReadOnlySpan<byte> dynamicPropsBytes))
				{
					displayDynamicItemProps = ItemStateLegacyUtil.GetString(dynamicPropsBytes);
				}
			}

			if (barricadeVersion > 8 && !remaining.IsEmpty)
			{
				rotation = remaining[0];
			}

			return true;
		}
	}
}
