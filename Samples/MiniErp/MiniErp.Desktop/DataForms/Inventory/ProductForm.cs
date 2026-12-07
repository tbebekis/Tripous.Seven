namespace MiniErp.Desktop;

/// <summary>
/// Adds image actions to the standard product form.
/// </summary>
public sealed class ProductForm : AppDataForm
{
    const int MaxImageBytes = 8 * 1024 * 1024;
    MenuItem mnuAddImage;
    MenuItem mnuPreviewImage;

    // ● private
    /// <summary>
    /// Limits a default-unit editor to units available in the current product edit.
    /// </summary>
    void RefreshUnitChoices(ControlBinding Binding, ComboBox Box, ProductDataModule Product)
    {
        HashSet<string> Units = Product.GetApplicableUnitIds();
        List<LookupItem> Choices = Binding.LookupSource.GetList()
            .Where(Item => !Item.IsNullItem && Item.Value is string Id && Units.Contains(Id))
            .ToList();
        Choices.Insert(0, new LookupItem(null, "Use Base Unit", IsNullItem: true));

        string Selected = Product.CurrentRow?.Field<string>(Binding.FieldName);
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
    /// Returns whether the current product can accept an image.
    /// </summary>
    bool CanAddImage()
    {
        return IsEditableForm && FormState is DataFormState.Insert or DataFormState.Edit && Module?.CurrentRow != null;
    }
    /// <summary>
    /// Returns the image on the current product image row.
    /// </summary>
    byte[] GetSelectedImage()
    {
        if (FormState == DataFormState.List)
        {
            return null;
        }

        return Module?.GetTable("ProductImage").CurrentRow?["ImageBlob"] as byte[];
    }
    /// <summary>
    /// Adds an image row to the current product edit.
    /// </summary>
    async Task AddImage()
    {
        if (!CanAddImage())
        {
            return;
        }

        DataRow Product = Module.CurrentRow;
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
                long Length = Stream.Length;
                if (Length <= 0 || Length > MaxImageBytes)
                {
                    throw new InvalidOperationException("Choose a PNG or JPEG image up to 8 MB.");
                }

                Bytes = new byte[(int)Length];
                await Stream.ReadExactlyAsync(Bytes);
            }

            using (MemoryStream Stream = new(Bytes))
            using (Bitmap Image = new(Stream))
            {
                if (!CanAddImage() || !ReferenceEquals(Product, Module.CurrentRow))
                {
                    return;
                }

                MemTable tblImages = Module.GetTable("ProductImage");
                DataRow Row = tblImages.NewRow();
                string Name = System.IO.Path.GetFileNameWithoutExtension(FileName);
                Row["Name"] = Name[..Math.Min(Name.Length, 96)];
                Row["ImageBlob"] = Bytes;
                tblImages.Rows.Add(Row);
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }
    /// <summary>
    /// Previews the selected image in an owned dialog.
    /// </summary>
    async Task PreviewImage()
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

    // ● protected
    /// <summary>
    /// Refreshes the commercial unit selectors when opening the item or their dropdowns.
    /// </summary>
    protected override void FormStateChanged()
    {
        base.FormStateChanged();
        if (FormState == DataFormState.List || ItemPage == null || Module is not ProductDataModule Product)
        {
            return;
        }

        foreach (ControlBinding Binding in ItemPage.Binders.SelectMany(Binder => Binder.Bindings))
        {
            if (Binding.FieldName is not ("SalesUnitOfMeasureId" or "PurchaseUnitOfMeasureId")
                || Binding.Control is not ComboBox Box)
            {
                continue;
            }

            if (Box.Tag is not ControlBinding)
            {
                Box.Tag = Binding;
                Box.DropDownOpened += (_, _) => RefreshUnitChoices(Binding, Box, Product);
            }
            RefreshUnitChoices(Binding, Box, Product);
        }
    }

    /// <summary>
    /// Adds product image actions to the Home menu.
    /// </summary>
    protected override ContextMenu CreateHomeMenu()
    {
        ContextMenu Menu = base.CreateHomeMenu() ?? new();
        mnuAddImage = Menu.Items.AddMenuItem("Add Product Image", async (_, _) => await AddImage());
        mnuPreviewImage = Menu.Items.AddMenuItem("Preview Product Image", async (_, _) => await PreviewImage());
        return Menu;
    }
    /// <summary>
    /// Enables image actions according to the product edit and selection.
    /// </summary>
    protected override void UpdateHomeMenuItems()
    {
        base.UpdateHomeMenuItems();
        mnuAddImage.IsEnabled = CanAddImage();
        mnuPreviewImage.IsEnabled = GetSelectedImage()?.Length > 0;
    }
}
