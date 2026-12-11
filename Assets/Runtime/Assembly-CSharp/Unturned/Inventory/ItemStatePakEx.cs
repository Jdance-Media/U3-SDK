////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using SDG.NetPak;
using System;
using System.Collections.Generic;

namespace SDG.Unturned
{
	public static class ItemStatePakEx
	{
		private static readonly Type[] stateTypes = FindStateTypes();
		private static readonly Dictionary<Type, uint> stateTypeIndices = BuildStateTypeIndices();
		private static readonly int stateTypeBitCount = NetPakConst.CountBits((uint) stateTypes.Length);

		// Jdance 2026-12-10: I don't like this setup, but I'll stick with it for now until I find a
		// better option.
		private static Type[] FindStateTypes()
		{
			List<Type> types = new List<Type>();
			foreach (Type type in typeof(IItemState).Assembly.GetTypes())
			{
				if (type.IsClass && !type.IsAbstract && typeof(IItemState).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null)
				{
					types.Add(type);
				}
			}

			types.Sort((lhs, rhs) => string.CompareOrdinal(lhs.FullName, rhs.FullName));
			return types.ToArray();
		}

		private static Dictionary<Type, uint> BuildStateTypeIndices()
		{
			Dictionary<Type, uint> indices = new Dictionary<Type, uint>();
			for (int index = 0; index < stateTypes.Length; ++index)
			{
				indices.Add(stateTypes[index], (uint) (index + 1));
			}
			return indices;
		}

		public static bool WriteTypedItemState(this NetPakWriter writer, IItemState state)
		{
			if (state == null)
			{
				return writer.WriteBits(0, stateTypeBitCount);
			}

			if (!stateTypeIndices.TryGetValue(state.GetType(), out uint typeIndex))
			{
				writer.WriteBits(0, stateTypeBitCount);
				return false;
			}

			bool success = writer.WriteBits(typeIndex, stateTypeBitCount);
			state.Write(writer);
			return success;
		}

		public static bool ReadTypedItemState<T>(this NetPakReader reader, out T state) where T : class, IItemState
		{
			state = null;
			if (!reader.ReadBits(stateTypeBitCount, out uint typeIndex))
			{
				return false;
			}

			if (typeIndex == 0)
			{
				return true;
			}

			if (typeIndex > stateTypes.Length)
			{
				return false;
			}

			IItemState instance = (IItemState) Activator.CreateInstance(stateTypes[typeIndex - 1]);
			bool success = instance.Read(reader);
			state = instance as T;
			return success && state != null;
		}

		public static bool WriteItemState(this NetPakWriter writer, IItemState state)
		{
			bool success = writer.AlignToByte();
			success &= writer.Flush();
			int lengthIndex = writer.writeByteIndex;
			success &= writer.WriteUInt16(0);
			success &= writer.Flush();
			int startIndex = writer.writeByteIndex;

			state?.Write(writer);

			success &= writer.AlignToByte();
			success &= writer.Flush();
			int length = writer.writeByteIndex - startIndex;
			if (!success || writer.errors != NetPakWriter.EErrorFlags.None || length > ushort.MaxValue)
			{
				return false;
			}

			writer.buffer[lengthIndex] = (byte) length;
			writer.buffer[lengthIndex + 1] = (byte) (length >> 8);
			return true;
		}

		public static bool ReadItemState(this NetPakReader reader, IItemState state)
		{
			bool success = reader.AlignToByte();
			success &= reader.ReadUInt16(out ushort length);
			if (!success)
			{
				return false;
			}

			int endBitPosition = GetBitPosition(reader) + length * 8;
			if (state != null)
			{
				success &= state.Read(reader);
			}

			int remainingBits = endBitPosition - GetBitPosition(reader);
			if (remainingBits < 0)
			{
				return false;
			}

			while (remainingBits > 0)
			{
				int bitCount = Math.Min(remainingBits, 32);
				success &= reader.ReadBits(bitCount, out _);
				remainingBits -= bitCount;
			}

			return success;
		}

		private static int GetBitPosition(NetPakReader reader)
		{
			return reader.readByteIndex * 8 - reader.scratchBitCount;
		}
	}
}
