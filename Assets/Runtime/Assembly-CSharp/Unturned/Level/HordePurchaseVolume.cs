////////////////////////////////////////////////////////////////////////////////////////
// This file is part of the U3 SDK: https://github.com/smartlydressedgames/u3-sdk/    //
// Please refer to the included LICENSE.txt for copyright notice and license details. //
////////////////////////////////////////////////////////////////////////////////////////

using SDG.Framework.IO.FormattedFiles;

namespace SDG.Unturned
{
	public class HordePurchaseVolume : LevelVolume<HordePurchaseVolume, HordePurchaseVolumeManager>
	{
		public override ISleekElement CreateMenu()
		{
			ISleekElement menu = new Menu(this);
			AppendBaseMenu(menu);
			return menu;
		}

		[System.Obsolete("Marked for removal. Use itemRef.")]
		public ushort id;
		internal System.Guid _itemGuid;
		public uint cost;

		public CachingBcAssetRef itemRef
		{
			get => new CachingBcAssetRef(_itemGuid, EAssetType.ITEM, id);
			set
			{
				id = value.LegacyId;
				_itemGuid = value.Guid;
			}
		}

		protected override void readHierarchyItem(IFormattedFileReader reader)
		{
			base.readHierarchyItem(reader);

			if (reader.containsKey("Item_ID"))
			{
				CachingBcAssetRef.TryParse(reader.readValue("Item_ID"), EAssetType.ITEM, out CachingBcAssetRef parsedItemRef);
				itemRef = parsedItemRef;
			}

			if (reader.containsKey("Cost"))
				cost = reader.readValue<uint>("Cost");
		}

		protected override void writeHierarchyItem(IFormattedFileWriter writer)
		{
			base.writeHierarchyItem(writer);

			if (_itemGuid != System.Guid.Empty)
				writer.writeValue("Item_ID", _itemGuid);
			else
				writer.writeValue("Item_ID", id);
			writer.writeValue("Cost", cost);
		}

		private class Menu : SleekWrapper
		{
			public Menu(HordePurchaseVolume volume)
			{
				this.volume = volume;

				SizeOffset_X = 400;
				SizeOffset_Y = 100;

				SleekBcAssetField idField = new SleekBcAssetField(EAssetType.ITEM);
				idField.SizeOffset_X = 200;
				idField.SizeOffset_Y = 60;
				idField.Value = volume.itemRef;
				idField.AddLabel("Item GUID/ID", ESleekSide.RIGHT);
				idField.OnValueChanged += OnIdChanged;
				AddChild(idField);

				ISleekUInt32Field costField = Glazier.Get().CreateUInt32Field();
				costField.PositionOffset_Y = 70;
				costField.SizeOffset_X = 200;
				costField.SizeOffset_Y = 30;
				costField.Value = volume.cost;
				costField.AddLabel("Cost", ESleekSide.RIGHT);
				costField.OnValueChanged += OnCostChanged;
				AddChild(costField);
			}

			private void OnIdChanged(SleekBcAssetField field)
			{
				volume.itemRef = field.Value;
				SDG.Framework.Devkit.LevelHierarchy.MarkDirty();
			}

			private void OnCostChanged(ISleekUInt32Field field, uint state)
			{
				volume.cost = state;
				SDG.Framework.Devkit.LevelHierarchy.MarkDirty();
			}

			private HordePurchaseVolume volume;
		}
	}
}
