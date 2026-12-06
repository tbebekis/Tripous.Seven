namespace MiniErp.Desktop;

/// <summary>
/// Provides desktop actions for commercial documents.
/// </summary>
public abstract class DocumentDataForm : AppDataForm
{
    // ● private fields
    readonly GroupGrid fListGrid;
    protected Button btnPost;

    // ● private
    /// <summary>
    /// Indicates whether the open document can be posted.
    /// </summary>
    bool CanPost()
    {
        return IsEditableForm && FormState == DataFormState.Edit &&
            Module is DocumentDataModule { Status: TradeStatus.Draft } Document && !Document.HasChanges();
    }

    /// <summary>
    /// Indicates whether the current document is locked.
    /// </summary>
    bool IsDocumentLocked()
    {
        return Module is DocumentDataModule { Status: not (TradeStatus.None or TradeStatus.Draft) };
    }

    /// <summary>
    /// Confirms posting and reloads the finalized document in the item view.
    /// </summary>
    async Task ExecutePost()
    {
        if (!CanPost() || Module is not DocumentDataModule Document)
        {
            return;
        }

        if (!await MessageBox.YesNo($"Post {CurrentRow["Code"]} and assign its final number?", this))
        {
            return;
        }

        try
        {
            object Id = Document.Id;
            string Code = Document.Post();
            fListTargetId = Id;
            ListIsDirty = true;
            await ExecuteEditAsync(Id);
            UpdateUi();
            await MessageBox.Info($"Document {Code} was posted.", this);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }

    // ● protected
    /// <summary>
    /// Confirms a transformation, opens the new draft, and refreshes the source.
    /// </summary>
    protected async Task OpenTransformedDocument(string FormName, string Title, Func<DocumentDataModule> CreateDraft)
    {
        if (!await MessageBox.YesNo($"Create a {Title} from {CurrentRow["Code"]}?", this))
        {
            return;
        }
        try
        {
            DocumentDataModule Draft = CreateDraft();
            DataFormContext Context = DataFormContext.CreateWithDataSource(FormName, Draft, this, DataFormContext.RegistryFinder);
            Context.StartAction = DataFormAction.Insert;
            await AppFormDialog.ShowModalDataForm(Context);
            await Execute(DataFormAction.Refresh);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }

    /// <summary>
    /// Gets the caption of the posting command.
    /// </summary>
    protected abstract string PostCommandTitle { get; }

    /// <summary>
    /// Displays status names while retaining the stored status values.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ShowListEnum<TradeStatus>("Status");
    }

    /// <summary>
    /// Displays stored enum values by name in a document list column.
    /// </summary>
    protected void ShowListEnum<T>(string ColumnName) where T : struct, Enum
    {
        ListGridColumns.ShowEnum<T>(fListGrid, ColumnName);
    }

    /// <summary>
    /// Places the posting command after Save on the document toolbar.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnPost = ToolBar.AddButton("document_mark_as_final.png", PostCommandTitle, ExecutePost);
        ToolBar.PlaceControlAfter(btnSave, btnPost);
        return true;
    }

    /// <summary>
    /// Disables changes to posted orders.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnSave.IsEnabled = btnSave.IsEnabled && !IsDocumentLocked();
        btnPost.IsEnabled = CanPost();
        btnDelete.IsEnabled = btnDelete.IsEnabled && Convert.ToInt32(ListCurrentRow?["Status"]) == (int)TradeStatus.Draft;
    }

    /// <summary>
    /// Shows posted order fields and lines as read-only.
    /// </summary>
    protected override void EnableControls()
    {
        base.EnableControls();
        ItemPage?.SetReadOnly(IsReadOnlyForm || IsDocumentLocked());
    }
    /// <summary>
    /// Completes any active editor and displays the generated code after the first save.
    /// </summary>
    protected override async Task ExecuteSave()
    {
        if (IsDocumentLocked())
        {
            return;
        }

        GroupGrid Grid = ItemPage?.GetVisualDescendants().OfType<GroupGrid>().FirstOrDefault(Item => Item.IsEditing);
        if (Grid != null)
        {
            GroupGridInplaceEditorBase Editor = Grid.GetVisualChildren().OfType<GroupGridInplaceEditorBase>().FirstOrDefault();
            if (Editor == null || !Grid.CommitEdit(Editor.Value))
            {
                await MessageBox.Error("Finish editing the current order line before saving.", this);
                return;
            }
        }

        // A shortcut can save while the date editor still has focus. Commit its text before saving.
        btnSave.Focus();
        bool WasInsert = FormState == DataFormState.Insert;
        try
        {
            await base.ExecuteSave();
            if (WasInsert && ItemPage != null && Module != null)
            {
                foreach (ItemBinder Binder in ItemPage.Binders.Where(Binder => ReferenceEquals(Binder.RowProvider, Module.ItemTable)))
                {
                    foreach (ControlBinding Binding in Binder.Bindings.Where(Binding => Binding.FieldName == "Code"))
                    {
                        ControlBindingHelper.Refresh(Binder.RowProvider, Binding);
                    }
                }
            }
        }
        catch (TripousBusinessException Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }

    /// <summary>
    /// Creates the document form.
    /// </summary>
    protected DocumentDataForm()
    {
        fListGrid = this.FindControl<GroupGrid>("gridList");
        fListGrid.CurrentRowChanged += (_, _) =>
        {
            if (FormState == DataFormState.List)
            {
                UpdateUi();
            }
        };
    }
}
