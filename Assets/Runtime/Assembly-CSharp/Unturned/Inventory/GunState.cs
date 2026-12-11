////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.UIElements;

namespace SDG.Unturned
{
	public sealed class GunState : IItemState
	{
		public AssetReference<ItemSightAsset> sightRef;
		public AssetReference<ItemTacticalAsset> tacticalRef;
		public AssetReference<ItemGripAsset> gripRef;
		public AssetReference<ItemBarrelAsset> barrelRef;
		public AssetReference<ItemMagazineAsset> magazineRef;

		public byte ammo;
		public EFiremode firemode;
		public bool isTacticalActive;

		public byte sightQuality;
		public byte tacticalQuality;
		public byte gripQuality;
		public byte barrelQuality;
		public byte magazineQuality;

		public void Write(NetPakWriter writer)
		{
			writer.WriteBit(sightRef.isValid);
			if (sightRef.isValid)
			{
				writer.WriteAssetReference(sightRef);
				writer.WriteUInt8(sightQuality);
			}

			writer.WriteBit(tacticalRef.isValid);
			if (tacticalRef.isValid)
			{
				writer.WriteAssetReference(tacticalRef);
				writer.WriteUInt8(tacticalQuality);
			}

			writer.WriteBit(gripRef.isValid);
			if (gripRef.isValid)
			{
				writer.WriteAssetReference(gripRef);
				writer.WriteUInt8(gripQuality);
			}

			writer.WriteBit(barrelRef.isValid);
			if (barrelRef.isValid)
			{
				writer.WriteAssetReference(barrelRef);
				writer.WriteUInt8(barrelQuality);
			}

			writer.WriteBit(magazineRef.isValid);
			if (magazineRef.isValid)
			{
				writer.WriteAssetReference(magazineRef);
				writer.WriteUInt8(magazineQuality);
			}

			writer.WriteUInt8(ammo);
			writer.WriteEnum(firemode);
			writer.WriteBit(isTacticalActive);
		}

		public bool Read(NetPakReader reader)
		{
			bool success = reader.ReadBit(out bool sightValid);
			if (sightValid)
			{
				success &= reader.ReadAssetReference<ItemSightAsset>(out sightRef);
				success &= reader.ReadUInt8(out sightQuality);
			}

			success &= reader.ReadBit(out bool tacticalValid);
			if (tacticalValid)
			{
				success &= reader.ReadAssetReference<ItemTacticalAsset>(out tacticalRef);
				success &= reader.ReadUInt8(out tacticalQuality);
			}

			success &= reader.ReadBit(out bool gripValid);
			if (gripValid)
			{
				success &= reader.ReadAssetReference<ItemGripAsset>(out gripRef);
				success &= reader.ReadUInt8(out gripQuality);
			}

			success &= reader.ReadBit(out bool barrelValid);
			if (barrelValid)
			{
				success &= reader.ReadAssetReference<ItemBarrelAsset>(out barrelRef);
				success &= reader.ReadUInt8(out barrelQuality);
			}

			success &= reader.ReadBit(out bool magazineValid);
			if (magazineValid)
			{
				success &= reader.ReadAssetReference<ItemMagazineAsset>(out magazineRef);
				success &= reader.ReadUInt8(out magazineQuality);
			}

			success &= reader.ReadUInt8(out ammo);
			success &= reader.ReadEnum(out firemode);
			success &= reader.ReadBit(out isTacticalActive);
			return success;
		}

		private const byte SAVEDATA_VERSION_INITIAL = 1;
		private const byte SAVEDATA_VERSION_NEWEST = SAVEDATA_VERSION_INITIAL;

		public void Write(River river)
		{
			river.writeByte(SAVEDATA_VERSION_NEWEST);
			river.writeGUID(sightRef.GUID);
			river.writeByte(sightQuality);
			river.writeGUID(tacticalRef.GUID);
			river.writeByte(tacticalQuality);
			river.writeGUID(gripRef.GUID);
			river.writeByte(gripQuality);
			river.writeGUID(barrelRef.GUID);
			river.writeByte(barrelQuality);
			river.writeGUID(magazineRef.GUID);
			river.writeByte(magazineQuality);
			river.writeByte(ammo);
			river.writeByte((byte) firemode);
			river.writeBoolean(isTacticalActive);
		}

		public void Read(River river)
		{
			byte version = river.readByte();
			sightRef = new AssetReference<ItemSightAsset>(river.readGUID());
			sightQuality = river.readByte();
			tacticalRef = new AssetReference<ItemTacticalAsset>(river.readGUID());
			tacticalQuality = river.readByte();
			gripRef = new AssetReference<ItemGripAsset>(river.readGUID());
			gripQuality = river.readByte();
			barrelRef = new AssetReference<ItemBarrelAsset>(river.readGUID());
			barrelQuality = river.readByte();
			magazineRef = new AssetReference<ItemMagazineAsset>(river.readGUID());
			magazineQuality = river.readByte();
			ammo = river.readByte();
			firemode = (EFiremode) river.readByte();
			isTacticalActive = river.readBoolean();
		}

		public byte[] ToLegacyState()
		{
			byte[] state = new byte[18];
			Span<byte> span = state;
			ItemStateLegacyUtil.WriteItemId(span, sightRef);
			ItemStateLegacyUtil.WriteItemId(span[2..], tacticalRef);
			ItemStateLegacyUtil.WriteItemId(span[4..], gripRef);
			ItemStateLegacyUtil.WriteItemId(span[6..], barrelRef);
			ItemStateLegacyUtil.WriteItemId(span[8..], magazineRef);
			span[10] = ammo;
			span[11] = (byte) firemode;
			span[12] = ItemStateLegacyUtil.ToByte(isTacticalActive);
			span[13] = sightQuality;
			span[14] = tacticalQuality;
			span[15] = gripQuality;
			span[16] = barrelQuality;
			span[17] = magazineQuality;
			return state;
		}

		public bool FromLegacyState(ReadOnlySpan<byte> state)
		{
			if (state.Length < 18)
			{
				return false;
			}

			sightRef = ItemStateLegacyUtil.ReadItemId<ItemSightAsset>(state);
			tacticalRef = ItemStateLegacyUtil.ReadItemId<ItemTacticalAsset>(state[2..]);
			gripRef = ItemStateLegacyUtil.ReadItemId<ItemGripAsset>(state[4..]);
			barrelRef = ItemStateLegacyUtil.ReadItemId<ItemBarrelAsset>(state[6..]);
			magazineRef = ItemStateLegacyUtil.ReadItemId<ItemMagazineAsset>(state[8..]);
			ammo = state[10];
			firemode = (EFiremode) state[11];
			isTacticalActive = state[12] == 1;
			sightQuality = state[13];
			tacticalQuality = state[14];
			gripQuality = state[15];
			barrelQuality = state[16];
			magazineQuality = state[17];
			return true;
		}
	}
}
