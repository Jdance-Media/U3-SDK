////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SDG.Unturned
{
	public class ItemTable
	{
		private List<ItemTier> _tiers;
		public List<ItemTier> tiers => _tiers;

		private Color _color;
		public Color color
		{
			get => _color;

			set
			{
				_color = value;

				for (byte x = 0; x < Regions.WORLD_SIZE; x++)
				{
					for (byte y = 0; y < Regions.WORLD_SIZE; y++)
					{
						for (ushort itemIndex = 0; itemIndex < LevelItems.spawns[x, y].Count; itemIndex++)
						{
							ItemSpawnpoint spawn = LevelItems.spawns[x, y][itemIndex];

							if (spawn.type == EditorSpawns.selectedItem)
							{
								spawn.node.GetComponent<Renderer>().material.color = color;
							}
						}

						EditorSpawns.itemSpawn.GetComponent<Renderer>().material.color = color;
					}
				}
			}
		}

		//private string _name;
		//public string name
		//{
		//	get { return _name; }
		//}
		public string name;

		[Obsolete("Marked for removal. Setting will not change the table!")]
		public ushort tableID;

		private CachingBcAssetRef _tableRef;

		public CachingBcAssetRef tableRef
		{
			get
			{
				if (tableID != _tableRef.LegacyId)
				{
					_tableRef = new CachingBcAssetRef(EAssetType.SPAWN, tableID);
				}

				return _tableRef;
			}
			set
			{
				_tableRef = value;
				tableID = value.LegacyId;
			}
		}

		public void addTier(string name)
		{
			if (tiers.Count == byte.MaxValue)
			{
				return;
			}

			for (int index = 0; index < tiers.Count; index++)
			{
				if (tiers[index].name == name)
				{
					return;
				}
			}

			if (tiers.Count == 0)
			{
				tiers.Add(new ItemTier(new List<ItemSpawn>(), name, 1));
			}
			else
			{
				tiers.Add(new ItemTier(new List<ItemSpawn>(), name, 0));
			}
		}

		public void removeTier(int tierIndex)
		{
			updateChance(tierIndex, 0);

			tiers.RemoveAt(tierIndex);
		}

		[Obsolete("Marked for removal. Use AddItem(byte, ItemAsset).")]
		public void addItem(byte tierIndex, ushort id)
		{
			tiers[tierIndex].addItem(id);
		}

		// Implicit casting will work as the asset overload.
		public void AddItem(byte tierIndex, CachingBcAssetRef assetRef)
		{
			tiers[tierIndex].AddItem(assetRef);
		}

		public void removeItem(byte tierIndex, byte itemIndex)
		{
			tiers[tierIndex].removeItem(itemIndex);
		}

		// Jdance 2026-11-19: These older tables utilize the legacy editor system of using tiers and
		// ushort IDs. That functionality could potentially be removed from the editor, or phased out.
		[Obsolete("Marked for removal. Do not use legacy IDs for resolving assets.")]
		public ushort getItem()
		{
			if (_tableRef.IsAssigned)
			{
				return SpawnTableTool.ResolveLegacyId(tableRef.Get() as SpawnAsset, EAssetType.ITEM, OnGetSpawnTableErrorContext);
			}

			return SelectRandomSpawn()?.item ?? 0;
		}

		public ItemAsset GetItem()
		{
			if (_tableRef.IsAssigned)
			{
				return SpawnTableTool.Resolve(_tableRef.Get<SpawnAsset>(), EAssetType.ITEM, OnGetSpawnTableErrorContext) as ItemAsset;
			}

			return SelectRandomSpawn()?.GetAsset();
		}

		public ItemSpawn SelectRandomSpawn()
		{
			float random = Random.value;

			if (tiers.Count == 0)
			{
				return null;
			}

			for (int index = 0; index < tiers.Count; index++)
			{
				if (random < tiers[index].chance)
				{
					return SelectRandomSpawn(tiers[index]);
				}
			}

			return SelectRandomSpawn(tiers[Random.Range(0, tiers.Count)]);
		}

		public ItemSpawn SelectRandomSpawn(ItemTier tier)
		{
			return tier.table.Count > 0 ? tier.table[Random.Range(0, tier.table.Count)] : null;
		}


		public void buildTable()
		{
			List<ItemTier> sorted = new List<ItemTier>();

			for (int tierIndex = 0; tierIndex < tiers.Count; tierIndex++)
			{
				if (sorted.Count == 0)
				{
					sorted.Add(tiers[tierIndex]);
					continue;
				}

				bool sort = false;
				for (int sortedIndex = 0; sortedIndex < sorted.Count; sortedIndex++)
				{
					if (tiers[tierIndex].chance < sorted[sortedIndex].chance)
					{
						sort = true;
						sorted.Insert(sortedIndex, tiers[tierIndex]);
						break;
					}
				}

				if (!sort)
				{
					sorted.Add(tiers[tierIndex]);
				}
			}

			float total = 0;
			for (int index = 0; index < sorted.Count; index++)
			{
				total += sorted[index].chance;
				sorted[index].chance = total;
			}

			_tiers = sorted;
		}

		public void updateChance(int tierIndex, float chance)
		{
			float change = chance - tiers[tierIndex].chance;
			tiers[tierIndex].chance = chance;

			if (tiers.Count < 2)
			{
				// Don't normalize tiers if this is the only entry. (public issue #4720)
				return;
			}

			float remaining = Mathf.Abs(change);
			while (remaining > 0.001f)
			{
				int others = 0;

				for (int index = 0; index < tiers.Count; index++)
				{
					if (((change < 0 && tiers[index].chance < 1) || (change > 0 && tiers[index].chance > 0)) && index != tierIndex)
					{
						others++;
					}
				}

				if (others == 0)
				{
					break;
				}

				float split = remaining / others;

				for (int index = 0; index < tiers.Count; index++)
				{
					if (((change < 0 && tiers[index].chance < 1) || (change > 0 && tiers[index].chance > 0)) && index != tierIndex)
					{
						if (change > 0)
						{
							if (tiers[index].chance >= split)
							{
								remaining -= split;
								tiers[index].chance -= split;
							}
							else
							{
								remaining -= tiers[index].chance;
								tiers[index].chance = 0;
							}
						}
						else
						{
							if (tiers[index].chance <= 1 - split)
							{
								remaining -= split;
								tiers[index].chance += split;
							}
							else
							{
								remaining -= 1 - tiers[index].chance;
								tiers[index].chance = 1;
							}
						}
					}
				}
			}

			float total = 0;
			for (int index = 0; index < tiers.Count; index++)
			{
				total += tiers[index].chance;
			}

			for (int index = 0; index < tiers.Count; index++)
			{
				tiers[index].chance /= total;
			}
		}

		public ItemTable(string newName)
		{
			_tiers = new List<ItemTier>();
			_color = Color.white;
			name = newName;
			tableID = 0;
			_tableRef = CachingBcAssetRef.Empty;
		}

		[Obsolete("Marked for removal. Use version that takes asset ref.")]
		public ItemTable(List<ItemTier> newTiers, Color newColor, string newName, ushort newTableID)
		{
			_tiers = newTiers;
			_color = newColor;
			name = newName;
			tableID = newTableID;
			_tableRef = new CachingBcAssetRef(EAssetType.SPAWN, tableID);
		}

		public ItemTable(List<ItemTier> newTiers, Color newColor, string newName, CachingBcAssetRef newTableRef)
		{
			_tiers = newTiers;
			_color = newColor;
			name = newName;
			tableID = newTableRef.LegacyId;
			_tableRef = newTableRef;
		}

		private string OnGetSpawnTableErrorContext()
		{
			return $"\"{Level.info.name}\" item table \"{name}\"";
		}

		internal string OnGetSpawnTableValidationErrorContext()
		{
			return $"\"{Level.info.name} item table \"{name}\" validation";
		}
	}
}
