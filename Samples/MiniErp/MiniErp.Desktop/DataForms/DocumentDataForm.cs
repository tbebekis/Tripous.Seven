using Avalonia.Input;
using Avalonia.Interactivity;

namespace MiniErp.Desktop;

/// <summary>
/// Provides desktop actions for commercial documents.
/// </summary>
public abstract class DocumentDataForm : AppDataForm
{
    // ● private fields
    readonly GroupGrid fListGrid;
    protected Button btnPost;
    Button btnEditProductName;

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
    /// Keeps the Post button from taking focus and resetting uncommitted input.
    /// </summary>
    void PreserveDraftOnPost(object Sender, PointerPressedEventArgs Args)
    {
        if (HasEditorDraft())
        {
            Args.Handled = true;
        }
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
        if (!CanPost() || HasEditorDraft() || Module is not DocumentDataModule Document)
        {
            return;
        }

        object Id = Document.Id;
        DataRow Row = CurrentRow;
        if (!await MessageBox.YesNo($"Post {Row["Code"]} and assign its final number?", this))
        {
            return;
        }

        if (!ReferenceEquals(Module, Document) || !CanPost() || HasEditorDraft()
            || !ReferenceEquals(CurrentRow, Row) || !Equals(Document.Id, Id))
        {
            return;
        }

        try
        {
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

    /// <summary>
    /// Checks that the owner is still open and attached after a dialog returns.
    /// </summary>
    bool HasOpenOwner()
    {
        return !IsClosing && TopLevel.GetTopLevel(this) is Window { IsVisible: true };
    }

    /// <summary>
    /// Indicates whether the current document allows product name changes.
    /// </summary>
    bool CanEditProductName()
    {
        return IsEditableForm && Module is TradeDataModule && !IsDocumentLocked()
            && FormState is DataFormState.Insert or DataFormState.Edit;
    }

    /// <summary>
    /// Returns the selected trade line if it still references a product.
    /// </summary>
    DataRow SelectedProductLine()
    {
        DataRow Row = ItemPage?.GetVisualDescendants().OfType<GroupGrid>()
            .Select(GroupGridBinder.GetCurrentRowView)
            .FirstOrDefault(View => View?.Row.Table.TableName == "TradeLine")?.Row;
        if (Row == null || Row.RowState is DataRowState.Deleted or DataRowState.Detached || Row.IsNull("ProductId"))
        {
            return null;
        }
        return Row;
    }

    /// <summary>
    /// Edits the product name stored on the current commercial document line.
    /// </summary>
    async Task ExecuteEditProductName()
    {
        if (!CanEditProductName())
        {
            return;
        }

        DataRow Row = SelectedProductLine();
        if (Row == null)
        {
            await MessageBox.Info("Select a line with a product first.", this);
            return;
        }

        object ProductId = Row["ProductId"];
        InputBoxData Input = await InputBox.ShowModal("Product Name", Row.Field<string>("ProductName") ?? "", this);
        if (!Input.Result || !HasOpenOwner() || !CanEditProductName()
            || !ReferenceEquals(Row, SelectedProductLine()) || !Equals(ProductId, Row["ProductId"]))
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(Input.Value) || Input.Value.Length > Row.Table.Columns["ProductName"].MaxLength)
        {
            await MessageBox.Error("Enter a product name between 1 and 128 characters.", this);
            return;
        }

        Row["ProductName"] = Input.Value;
        UpdateUi();
    }

    /// <summary>
    /// Checks that the original document is still open for transformation.
    /// </summary>
    bool IsCurrentSource(DataRow Source, object SourceId)
    {
        return HasOpenOwner() && IsEditableForm && FormState == DataFormState.Edit
            && ReferenceEquals(Source, CurrentRow) && Equals(SourceId, Module.Id);
    }

    // ● protected
    /// <summary>
    /// Confirms a transformation, opens the new draft, and refreshes the source.
    /// </summary>
    protected async Task OpenTransformedDocument(string FormName, string Title, Func<DocumentDataModule> CreateDraft)
    {
        DataRow Source = CurrentRow;
        if (Source == null || !IsEditableForm || FormState != DataFormState.Edit || !HasOpenOwner())
        {
            return;
        }

        object SourceId = Module.Id;
        if (!await MessageBox.YesNo($"Create a {Title} from {Source["Code"]}?", this)
            || !IsCurrentSource(Source, SourceId))
        {
            return;
        }
        try
        {
            DocumentDataModule Draft = CreateDraft();
            DataFormContext Context = DataFormContext.CreateWithDataSource(FormName, Draft, this, DataFormContext.RegistryFinder);
            Context.StartAction = DataFormAction.Insert;
            await AppFormDialog.ShowModalDataForm(Context);
            if (IsCurrentSource(Source, SourceId))
            {
                await Execute(DataFormAction.Refresh);
            }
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
    /// Places the posting command after Save on the document toolbar.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnPost = ToolBar.AddButton("document_mark_as_final.png", PostCommandTitle, ExecutePost);
        btnPost.AddHandler(PointerPressedEvent, PreserveDraftOnPost, RoutingStrategies.Tunnel);
        ToolBar.PlaceControlAfter(btnSave, btnPost);
        if (Module is TradeDataModule)
        {
            btnEditProductName = ToolBar.AddButton("table_edit.png", "Edit Product Name", ExecuteEditProductName);
            ToolBar.PlaceControlAfter(btnPost, btnEditProductName);
        }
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
        if (btnEditProductName != null)
        {
            btnEditProductName.IsEnabled = CanEditProductName();
        }
        btnDelete.IsEnabled = btnDelete.IsEnabled &&
            ListCurrentRow is DataRow Row && Row.Table.Columns.Contains("TradeStatus") &&
            Equals(Row["TradeStatus"], nameof(TradeStatus.Draft));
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
