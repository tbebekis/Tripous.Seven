using Avalonia.Media.Imaging;
using MiniErp.Common;

namespace MiniErp.RemApp;

/// <summary>
/// Edits commercial units and images in the remote product's working tables.
/// </summary>
public sealed class RemoteProductForm : RemoteDataForm
{
    const int MaxImageBytes = 8 * 1024 * 1024;
    MenuItem fAddImage;
    MenuItem fPreviewImage;

    /// <summary>
    /// Adds the available product image commands to Home.
    /// </summary>
    protected override ContextMenu CreateHomeMenu()
    {
        ContextMenu Menu = base.CreateHomeMenu() ?? new();
        fAddImage = Menu.Items.AddMenuItem("Add Product Image", async (_, _) => await AddImageAsync());
        fPreviewImage = Menu.Items.AddMenuItem("Preview Product Image", async (_, _) => await PreviewImageAsync());
        return Menu;
    }

    /// <summary>
    /// Enables image commands based on edit state and current selection.
    /// </summary>
    protected override void UpdateHomeMenuItems()
    {
        base.UpdateHomeMenuItems();
        fAddImage.IsEnabled = CanAddImage();
        fPreviewImage.IsEnabled = GetSelectedImage()?.Length > 0;
    }

    /// <summary>
    /// Refreshes the commercial unit selectors on entering the product editor.
    /// </summary>
    protected override void FormStateChanged()
    {
        base.FormStateChanged();
        if (FormState == DataFormState.List || ItemPage == null)
        {
            return;
        }

        foreach (ControlBinding Binding in ItemPage.Binders.SelectMany(Binder => Binder.Bindings))
        {
            if (Binding.FieldName is not ("SalesUnitOfMeasureId" or "PurchaseUnitOfMeasureId") ||
                Binding.Control is not ComboBox Box)
            {
                continue;
            }

            if (Box.Tag is not ControlBinding)
            {
                Box.Tag = Binding;
                Box.DropDownOpened += (_, _) => RefreshUnitChoices(Binding, Box);
            }
            RefreshUnitChoices(Binding, Box);
        }
    }

    /// <summary>
    /// Limits a default-unit editor to units available in the working item.
    /// </summary>
    void RefreshUnitChoices(ControlBinding Binding, ComboBox Box)
    {
        MemTable tblUnits = DataFormContext.DataSource.GetTable("ProductUnitOfMeasure");
        HashSet<string> Units = ProductUnits.GetApplicableIds(CurrentRow, tblUnits.Rows.Cast<DataRow>());
        List<LookupItem> Choices = Binding.LookupSource.GetList()
            .Where(Item => !Item.IsNullItem && Item.Value is string Id && Units.Contains(Id))
            .ToList();
        Choices.Insert(0, new LookupItem(null, "Use Base Unit", IsNullItem: true));

        string Selected = CurrentRow?.Field<string>(Binding.FieldName);
        Binding.IsRefreshing = true;
        try
        {
            Box.ItemsSource = Choices;
            Box.SelectedItem = Choices.FirstOrDefault(Item => Equals(Item.Value, Selected));
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
    }

    /// <summary>
    /// Checks that the current product can be edited.
    /// </summary>
    bool CanAddImage()
    {
        return IsEnabled && IsEditableForm && FormState.In(DataFormState.Insert | DataFormState.Edit) && CurrentRow != null;
    }

    /// <summary>
    /// Gets the bytes of the current image line.
    /// </summary>
    byte[] GetSelectedImage()
    {
        if (FormState == DataFormState.List)
        {
            return null;
        }

        return DataFormContext.DataSource.GetTable("ProductImage").CurrentRow?["ImageBlob"] as byte[];
    }

    /// <summary>
    /// Adds a validated image to the editable product using the server's detail defaults.
    /// </summary>
    async Task AddImageAsync()
    {
        if (!CanAddImage())
        {
            return;
        }

        DataRow Product = CurrentRow;
        try
        {
            string FileName = await Ui.OpenFileDialog(this, "png", "jpg", "jpeg");
            if (string.IsNullOrEmpty(FileName))
            {
                return;
            }

            byte[] Bytes;
            using (FileStream Stream = File.OpenRead(FileName))
            {
                if (Stream.Length is <= 0 or > MaxImageBytes)
                {
                    throw new InvalidOperationException("Choose a PNG or JPEG image up to 8 MB.");
                }

                Bytes = new byte[(int)Stream.Length];
                await Stream.ReadExactlyAsync(Bytes);
            }

            using (MemoryStream Stream = new(Bytes))
            using (Bitmap Bitmap = new(Stream))
            {
                if (!CanAddImage() || !ReferenceEquals(Product, CurrentRow) || this.GetParentWindow() == null)
                {
                    return;
                }
            }

            IsEnabled = false;
            try
            {
                IDataModule Source = DataFormContext.DataSource;
                MemTable tblImages = Source.GetTable("ProductImage");
                DataRow ImageRow = await Source.AddDetailAsync(tblImages);
                string Name = Path.GetFileNameWithoutExtension(FileName);
                ImageRow["Name"] = Name[..Math.Min(Name.Length, 96)];
                ImageRow["ImageBlob"] = Bytes;
                tblImages.CurrentRow = ImageRow;
            }
            finally
            {
                IsEnabled = true;
                UpdateUi();
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }

    /// <summary>
    /// Shows the selected image in an owned dialog.
    /// </summary>
    async Task PreviewImageAsync()
    {
        byte[] Bytes = GetSelectedImage();
        if (Bytes == null || Bytes.Length == 0)
        {
            return;
        }

        try
        {
            using (MemoryStream Stream = new(Bytes))
            using (Bitmap Source = new(Stream))
            {
                Window Owner = this.GetOwnerWindow();
                Window Dialog = new()
                {
                    Title = "Product Image",
                    Width = Math.Min(720, Owner.ClientSize.Width),
                    Height = Math.Min(540, Owner.ClientSize.Height),
                    ShowInTaskbar = false,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Content = new Image { Source = Source, Margin = new Thickness(12) },
                };
                await Dialog.ShowDialog(Owner);
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }
}
