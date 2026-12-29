using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Tripous.Data;
using Xunit;

namespace Tripous.Avalon.Desktop.Tests;

/// <summary>
/// Exercises the reference menu and row binding in an isolated desktop session.
/// </summary>
[Collection("Desktop session")]
public class ReferenceTests
{
    /// <summary>
    /// Checks wrapping, editor alignment and tooltip selection for a required lookup.
    /// </summary>
    [Fact]
    public async Task FieldLabelFitsItsColumnAndKeepsTheDisplayTitle()
    {
        using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
        {
            await Session.Dispatch(() =>
            {
                TableDef Table = new() { Name = "Product" };
                FieldDef Field = Table.AddString("PrimaryUnitId", TitleKey: "Primary Unit Of Measure Id", Flags: FieldFlags.Required);
                Field.LookupSource = "Unit";
                Grid Panel = UiItemPage.CreateColumnGrid();
                TextBox Editor = new() { Height = 24, Margin = new Thickness(0, 0, 0, 6) };
                UiItemContext Context = new() { CreateEditorFunc = (_, _) => Editor };
                UiItemPage.AddControlRow(Context, Panel, 0, Field, new ItemBinder(), new UiTableInfo());
                TextBlock Label = Assert.Single(Panel.Children.OfType<TextBlock>());
                Assert.Equal("Primary Unit Of Measure\u00A0*", Label.Text);
                Assert.Equal(Avalonia.Media.FontWeight.Bold, Label.FontWeight);
                Assert.Equal("Primary Unit Of Measure", ToolTip.GetTip(Label));
                Assert.Equal(Field.Name, Field.ToolTip);

                Panel.Measure(new Size(400, double.PositiveInfinity));
                Panel.Arrange(new Rect(0, 0, 400, Panel.DesiredSize.Height));
                Assert.True(Label.TextLayout.TextLines.Count > 1);
                Assert.True(Label.Bounds.Height >= Label.TextLayout.Height);
                Assert.InRange(Math.Abs(Label.Bounds.Center.Y - Editor.Bounds.Center.Y), 0, 1);

                Panel.Measure(new Size(1200, double.PositiveInfinity));
                Panel.Arrange(new Rect(0, 0, 1200, Panel.DesiredSize.Height));
                Assert.Single(Label.TextLayout.TextLines);
                Field.ToolTip = "Select the base unit";
                Assert.Equal(Field.ToolTip, ToolTip.GetTip(UiFactory.CreateFieldLabel(Field)));
            }, CancellationToken.None);
        }
    }

    /// <summary>
    /// Shows prompts only for editable search fields without changing locator values.
    /// </summary>
    [Fact]
    public async Task LocatorPromptsFollowEditorState()
    {
        using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
        {
            await Session.Dispatch(() =>
            {
                LocatorDef Definition = new() { KeyField = "Id", ResultFields = ["Id", "Code", "Name"] };
                Definition.AddSearchFields("Code");
                LocatorBox Box = new() { IsReadOnly = true, LocatorDef = Definition };
                Grid Panel = Assert.IsType<Grid>(Box.Content);
                TextBox Code = Assert.Single(Panel.Children.OfType<TextBox>(), Item => Equals(Item.Tag, "Code"));
                TextBox Name = Assert.Single(Panel.Children.OfType<TextBox>(), Item => Equals(Item.Tag, "Name"));
                Assert.Null(Code.PlaceholderText);
                Assert.Null(Name.PlaceholderText);
                Code.Text = "C1";
                Name.Text = "Customer";

                Box.IsReadOnly = false;
                Assert.Equal("Code", Code.PlaceholderText);
                Assert.Null(Name.PlaceholderText);
                Box.IsReadOnly = true;
                Assert.Null(Code.PlaceholderText);
                Assert.Equal("C1", Code.Text);
                Assert.Equal("Customer", Name.Text);
            }, CancellationToken.None);
        }
    }

    /// <summary>
    /// Tracks View dispatch while inheriting the standard Edit command.
    /// </summary>
    public sealed class ViewPage : ItemPage
    {
        /// <summary>
        /// Gets the number of View calls.
        /// </summary>
        public int ViewCalls { get; private set; }

        /// <inheritdoc />
        public override Task<DataFormContext> ExecuteReferenceView(ReferenceMenuCommandContext Context)
        {
            ViewCalls++;
            return base.ExecuteReferenceView(Context);
        }
    }

    /// <summary>
    /// Exposes the same command and menu state used when opening a reference menu.
    /// </summary>
    sealed class TestMenu : ReferenceContextMenu
    {
        /// <summary>
        /// Updates availability and returns the command for the current editor.
        /// </summary>
        public ReferenceMenuCommandContext Prepare(ReferenceMenuActionType Action)
        {
            EnableMenuItems();
            return CreateContext(Action);
        }
    }

    /// <summary>
    /// Routes a remote session's requests to a local test module without network traffic.
    /// </summary>
    public class SessionSource : DispatchProxy, IDetailReferenceSource
    {
        /// <summary>
        /// Gets or sets the module supplying the test row.
        /// </summary>
        public DataModule Source { get; set; }

        /// <inheritdoc />
        protected override object Invoke(MethodInfo Method, object[] Args)
        {
            return Method.Invoke(Source, Args);
        }

        /// <inheritdoc />
        public LookupSource GetLookup(FieldDef Field)
        {
            return DataRegistry.Lookups.Get(Field.LookupSource).Create();
        }

        /// <inheritdoc />
        public Task<LookupSource> ReloadLookupAsync(FieldDef Field)
        {
            return Task.FromResult(GetLookup(Field));
        }

        /// <inheritdoc />
        public Task<LocatorResult> SearchLocatorAsync(FieldDef Field, LocatorRequest Request)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Runs pending dialog and binding callbacks on the UI thread.
    /// </summary>
    static void Flush()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// Tests refresh nesting and propagation of exceptions with either initial state.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestoresRefreshState(bool Initial)
    {
        TripousBinding Binding = new() { IsRefreshing = Initial };
        InvalidOperationException Failure = new();
        Binding.RunRefreshing(() =>
        {
            Assert.True(Binding.IsRefreshing);
            Assert.Same(Failure, Assert.Throws<InvalidOperationException>(() => Binding.RunRefreshing(() =>
            {
                Assert.True(Binding.IsRefreshing);
                throw Failure;
            })));
            Assert.True(Binding.IsRefreshing);
        });
        Assert.Equal(Initial, Binding.IsRefreshing);
        Assert.Same(Failure, Assert.Throws<InvalidOperationException>(() => Binding.RunRefreshing(() => throw Failure)));
        Assert.Equal(Initial, Binding.IsRefreshing);
    }

    /// <summary>
    /// Changes a real lookup selection without posting to the row, then verifies normal editing resumes.
    /// </summary>
    static void CheckLookup(ControlBinding Binding)
    {
        ComboBox Box = Assert.IsType<ComboBox>(Binding.Control);
        int Writes = 0;
        Binding.Table.ColumnChanged += (_, Args) =>
        {
            if (Args.Column == Binding.DataColumn)
            {
                Writes++;
            }
        };
        Binding.RunRefreshing(() =>
        {
            Box.ItemsSource = Binding.LookupSource.GetList();
            Box.SelectedItem = Box.Items.OfType<LookupItem>().Single(Item => Equals(Item.Value, "B"));
        });
        Assert.Equal(0, Writes);
        Assert.Equal("A", Binding.Table.CurrentRow[Binding.FieldName]);
        Box.SelectedItem = Box.Items.OfType<LookupItem>().Single(Item => Equals(Item.Value, "A"));
        Box.SelectedItem = Box.Items.OfType<LookupItem>().Single(Item => Equals(Item.Value, "B"));
        Assert.Equal("B", Binding.Table.CurrentRow[Binding.FieldName]);
        Assert.True(Writes > 0);
    }

    /// <summary>
    /// Verifies menu availability, execution and direct calls for both independent permission checks.
    /// </summary>
    static void CheckDialog(ItemPage Page, ControlBinding Binding, FormDef Target, ModuleDef Module, Window Owner, bool Remote)
    {
        int Calls = 0;
        Page.DataFormContext.ReferenceDataSourceFactory = _ =>
        {
            Calls++;
            return Task.FromResult<IDataModule>(Module.Create(Page.DataFormContext.UserContext));
        };
        TestMenu Menu = new();
        Menu.Initialize(Page, Binding);
        foreach (var (FormLevel, ModuleLevel) in new[]
        {
            (UserLevel.Admin, UserLevel.User),
            (UserLevel.User, UserLevel.Admin),
            (UserLevel.User, UserLevel.User)
        })
        {
            Target.SecurityLevel = FormLevel;
            Module.SecurityLevel = ModuleLevel;
            bool Allowed = FormLevel == UserLevel.User && ModuleLevel == UserLevel.User;
            ReferenceMenuCommandContext Command = Menu.Prepare(ReferenceMenuActionType.ShowList);
            Assert.Equal(Allowed, Menu.mnuShowList.IsEnabled);
            Assert.Equal(Allowed, Menu.mnuAdd.IsEnabled);
            Assert.Equal(Allowed, Menu.mnuEdit.IsEnabled);
            if (Binding.LocatorDef != null)
            {
                Assert.Equal(Allowed, Menu.mnuView.IsEnabled);
            }
            Assert.Equal(Binding.LocatorDef == null, Menu.mnuReload.IsEnabled);
            if (!Allowed)
            {
                Assert.Null(Page.Execute(Menu.Prepare(ReferenceMenuActionType.Add)));
                Assert.Null(Page.Execute(Menu.Prepare(ReferenceMenuActionType.Edit)));
                Assert.Null(Page.Execute(Menu.Prepare(ReferenceMenuActionType.View)));
            }
            object Result = Page.Execute(Command);
            Flush();
            if (!Allowed)
            {
                Assert.Null(Result);
                Assert.True(Page.ExecuteReferenceShowList(Command).IsCompletedSuccessfully);
                Assert.True(Page.ExecuteReferenceView(Menu.Prepare(ReferenceMenuActionType.View)).IsCompletedSuccessfully);
                Assert.True(Page.ExecuteReferenceEdit(Menu.Prepare(ReferenceMenuActionType.Edit)).IsCompletedSuccessfully);
                Assert.True(Page.ExecuteReferenceAdd(Menu.Prepare(ReferenceMenuActionType.Add)).IsCompletedSuccessfully);
                Assert.Empty(Owner.OwnedWindows);
                Assert.Equal(0, Calls);
                continue;
            }

            AppFormDialog Dialog = Assert.Single(Owner.OwnedWindows.OfType<AppFormDialog>());
            Assert.Equal(Remote ? 1 : 0, Calls);
            Dialog.Close();
            Flush();
            Assert.True(Assert.IsAssignableFrom<Task>(Result).IsCompletedSuccessfully);
            if (Binding.LocatorDef != null)
            {
                CheckViewAndEdit(Assert.IsType<ViewPage>(Page), Menu, Owner, Binding);
                Assert.Equal(Remote ? 3 : 0, Calls);
            }
        }
    }

    /// <summary>
    /// Checks that only View invokes the override and opens a read-only form.
    /// </summary>
    static void CheckViewAndEdit(ViewPage Page, TestMenu Menu, Window Owner, ControlBinding Binding)
    {
        int PreviousCalls = Page.ViewCalls;
        object Original = Binding.Table.CurrentRow[Binding.FieldName];
        foreach (ReferenceMenuActionType Action in new[] { ReferenceMenuActionType.View, ReferenceMenuActionType.Edit })
        {
            object Result = Page.Execute(Menu.Prepare(Action));
            Flush();
            Assert.Equal(PreviousCalls + 1, Page.ViewCalls);
            AppFormDialog Dialog = Assert.Single(Owner.OwnedWindows.OfType<AppFormDialog>());
            DataForm Child = Assert.IsType<DataForm>(Dialog.Content);
            Assert.Equal(Original, Child.CurrentRow["Id"]);
            Assert.Equal(Action == ReferenceMenuActionType.View, Child.DataFormContext.ForceReadOnly);
            Assert.Equal(Action == ReferenceMenuActionType.View, Child.ItemPage.IsReadOnly);
            Dialog.Close();
            Flush();
            Assert.True(Assert.IsAssignableFrom<Task<DataFormContext>>(Result).IsCompletedSuccessfully);
            Assert.Equal(Original, Binding.Table.CurrentRow[Binding.FieldName]);
        }
    }

    /// <summary>
    /// Runs the local and remote dialog checks against a temporary SQLite database.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChecksReferencePermissions(bool Remote)
    {
        await RunFormCheck(Remote, (Form, Owner, Target, Choices, Pager) =>
        {
            ItemPage Page = Form.ItemPage;
            ControlBinding Binding = Page.Binders.SelectMany(Item => Item.Bindings).Single(Item => Item.FieldName == "ChoiceId");
            CheckDialog(Page, Binding, Target, Choices, Owner, Remote);
            CheckLookup(Binding);
            Binding.LookupSource = null;
            Binding.LocatorDef = new LocatorDef { Name = "Choice", Form = Target.Name };
            CheckDialog(Page, Binding, Target, Choices, Owner, Remote);
        });
    }

    /// <summary>
    /// Declining a workspace close preserves invalid input that has not reached the remote row.
    /// </summary>
    [Fact]
    public async Task WorkspaceClosePreservesInvalidDraft()
    {
        await RunFormCheck(true, (Form, Owner, Target, Choices, Pager) =>
        {
            Task<bool> Clean = Pager.ConfirmDiscardChangesAsync("Discard changes?");
            Assert.True(Clean.IsCompletedSuccessfully);
            Assert.True(Clean.Result);
            ControlBinding Binding = Form.ItemPage.ItemBinder.Bindings.Single(Item => Item.FieldName == "Quantity");
            TextBox Input = Assert.IsType<TextBox>(Binding.Control);
            Input.Focus();
            Input.Text = "invalid";
            Flush();
            Assert.False(Form.DataFormContext.DataSource.HasChanges());
            Task<bool> Question = Pager.ConfirmDiscardChangesAsync("Discard changes?");
            Flush();
            MessageBox Dialog = Assert.IsType<MessageBox>(Assert.Single(Owner.OwnedWindows));
            Button No = Dialog.GetVisualDescendants().OfType<Button>().Single(Item => Equals(Item.Content, "No"));
            No.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Flush();
            Assert.True(Question.IsCompletedSuccessfully);
            Assert.False(Question.Result);
            Assert.Equal("invalid", Input.Text);
            Assert.True(Input.IsFocused);
        });
    }

    /// <summary>
    /// Opens a bound form and runs the supplied check on the UI thread.
    /// </summary>
    static async Task RunFormCheck(bool Remote, Action<DataForm, Window, FormDef, ModuleDef, AppFormPagerHandler> Check)
    {
        using (HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(AvaloniaAssetsTests)))
        {
            await Session.Dispatch(() =>
            {
                Application.Current.Styles.Add(new FluentTheme());
                foreach (Type Type in new[] { typeof(ItemPage), typeof(ViewPage), typeof(DataForm), typeof(DataModule), typeof(LookupSource), typeof(ReferenceContextMenu) })
                {
                    TypeStore.Register(Type);
                }

                string Key = $"reference-{Guid.NewGuid():N}";
                string PathName = Path.Combine(Path.GetTempPath(), Key + ".db");
                DbConnectionInfo Info = new() { Name = Key, ConnectionString = $"Data Source={PathName};Pooling=False" };
                ModuleDef Work = new() { Name = "Work", ConnectionName = Key, UseFilters = false };
                ModuleDef Choices = new() { Name = "Choices", ConnectionName = Key, UseFilters = false };
                FormDef Parent = new() { Name = Work.Name, Module = Work.Name, ItemClassName = typeof(ViewPage).FullName };
                FormDef Target = new() { Name = Choices.Name, Module = Choices.Name };
                LookupDef Lookup = new() { Name = "Options", ConnectionName = Key, SqlText = "select Id, Name from Choices", Form = Target.Name };
                Window Owner = new() { Width = 900, Height = 600 };
                Window Previous = Ui.MainWindow;
                try
                {
                    Ui.MainWindow = Owner;
                    Db.Connections.Add(Info);
                    SqlStore Store = new(Info);
                    Store.ExecSql("create table Choices (Id text primary key, Name text)");
                    Store.ExecSql("insert into Choices values ('A','Alpha'), ('B','Beta')");
                    Store.ExecSql("create table Work (Id text primary key, ChoiceId text, Quantity integer)");
                    Store.ExecSql("insert into Work values ('1','A',1)");
                    Choices.Table.Name = Choices.Name;
                    Choices.Table.AddId();
                    Choices.Table.AddString("Name");
                    Choices.SelectList.Add("AllRows", Lookup.SqlText).UseFilters = false;
                    Work.Table.Name = Work.Name;
                    Work.Table.AddId();
                    Work.Table.AddString("ChoiceId").LookupSource = Lookup.Name;
                    Work.Table.AddInteger("Quantity");
                    Work.SelectList.Add("AllRows", "select Id, ChoiceId from Work").UseFilters = false;
                    DataRegistry.Modules.Add(Work);
                    DataRegistry.Modules.Add(Choices);
                    DataRegistry.Lookups.Add(Lookup);
                    DesktopRegistry.Forms.Add(Parent);
                    DesktopRegistry.Forms.Add(Target);

                    UserContext User = new(new AppUser { Id = "1", UserLevel = UserLevel.User, IsActive = true });
                    DataModule Module = Work.Create(User);
                    IDataModule Source = Module;
                    if (Remote)
                    {
                        Source = DispatchProxy.Create<IDataModule, SessionSource>();
                        ((SessionSource)Source).Source = Module;
                    }
                    DataFormContext Context = DataFormContext.CreateWithDataSource(Parent.Name, Source, Owner);
                    Context.UserContext = Remote ? User : null;
                    Context.StartAction = DataFormAction.Edit;
                    Context.RowId = "1";
                    TabControl Tabs = new();
                    Owner.Content = Tabs;
                    AppFormPagerHandler Pager = new(Tabs);
                    DataForm Form = Pager.ShowDataForm(Context);
                    Owner.Show();
                    Flush();
                    Check(Form, Owner, Target, Choices, Pager);
                }
                finally
                {
                    Owner.Close();
                    Ui.MainWindow = Previous;
                    DesktopRegistry.Forms.Remove(Target);
                    DesktopRegistry.Forms.Remove(Parent);
                    DataRegistry.Lookups.Remove(Lookup);
                    DataRegistry.Modules.Remove(Choices);
                    DataRegistry.Modules.Remove(Work);
                    DbSchemas.Remove(Key);
                    Db.Connections.Remove(Key);
                    File.Delete(PathName);
                }
            }, CancellationToken.None);
        }
    }
}
