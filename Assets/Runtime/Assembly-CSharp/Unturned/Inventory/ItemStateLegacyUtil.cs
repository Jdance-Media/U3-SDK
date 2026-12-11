////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using Steamworks;
using System;
using System.Buffers.Binary;
using System.Text;

namespace SDG.Unturned
{
	internal static class ItemStateLegacyUtil
	{
		internal static byte ToByte(bool value) => value ? (byte) 1 : (byte) 0;

		internal static void WriteSteamID(Span<byte> span, CSteamID value) => BinaryPrimitives.WriteUInt64LittleEndian(span, value.m_SteamID);

		internal static CSteamID ReadSteamID(ReadOnlySpan<byte> span) => new CSteamID(BinaryPrimitives.ReadUInt64LittleEndian(span));

		internal static void WriteItemId<T>(Span<byte> span, AssetReference<T> reference) where T : ItemAsset
		{
			BinaryPrimitives.WriteUInt16LittleEndian(span, reference.Find()?.id ?? (ushort) 0);
		}

		internal static AssetReference<T> ReadItemId<T>(ReadOnlySpan<byte> span) where T : ItemAsset
		{
			return Assets.find(EAssetType.ITEM, BinaryPrimitives.ReadUInt16LittleEndian(span)) is T asset ? new AssetReference<T>(asset.GUID) : AssetReference<T>.invalid;
		}

		internal static byte[] GetStringBytes(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return Array.Empty<byte>();
			}

			byte[] bytes = Encoding.UTF8.GetBytes(value);
			if (bytes.Length > byte.MaxValue)
			{
				Array.Resize(ref bytes, byte.MaxValue);
			}
			return bytes;
		}

		internal static string GetString(ReadOnlySpan<byte> bytes)
		{
			return bytes.IsEmpty ? string.Empty : Encoding.UTF8.GetString(bytes.ToArray());
		}

		internal static void WriteBytes(ref Span<byte> span, ReadOnlySpan<byte> bytes)
		{
			if (bytes.Length > byte.MaxValue)
			{
				bytes = bytes[..byte.MaxValue];
			}

			span[0] = (byte) bytes.Length;
			bytes.CopyTo(span[1..]);
			span = span[(1 + bytes.Length)..];
		}

		internal static bool TryReadBytes(ref ReadOnlySpan<byte> span, out ReadOnlySpan<byte> bytes)
		{
			if (span.IsEmpty || span.Length < 1 + span[0])
			{
				bytes = default;
				return false;
			}

			bytes = span.Slice(1, span[0]);
			span = span[(1 + bytes.Length)..];
			return true;
		}
	}
}
