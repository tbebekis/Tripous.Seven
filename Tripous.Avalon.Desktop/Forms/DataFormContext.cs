/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Holds the created objects and result data of a form opening operation.
/// </summary>
public class DataFormContext: FormContext
{
    // ● private
    /// <summary>
    /// Creates a data form context.
    /// </summary>
    /// <param name="FormId">The form identifier.</param>
    /// <param name="FormRegistryName">The form registry name.</param>
    /// <param name="Module">The data module to use.</param>
    /// <param name="Caller">The caller control.</param>
    /// <returns>The created data form context.</returns>
    static DataFormContext CreateCore(string FormId, string FormRegistryName, DataModule Module, Control Caller)
    {
        if (string.IsNullOrWhiteSpace(FormRegistryName))
            throw new ArgumentNullException(nameof(FormRegistryName));

        FormDef FormDef = DesktopRegistry.Forms.Get(FormRegistryName);
        if (string.IsNullOrWhiteSpace(FormDef.Module))
            throw new TripousDesktopException($"Form '{FormRegistryName}' has no Module.");

        ModuleDef ModuleDef = DataRegistry.Modules.Get(FormDef.Module);
        if (Module != null && !ModuleDef.Name.IsSameText(Module.ModuleDef.Name))
            throw new TripousDesktopException($"Form '{FormRegistryName}' cannot use module '{Module.ModuleDef.Name}'.");

        return new DataFormContext
        {
            FormId = FormId,
            ClassName = FormDef.ClassName,
            Caller = Caller ?? Ui.MainWindow,
            RegistryName = FormRegistryName,
            FormDef = FormDef,
            ModuleDef = ModuleDef,
            DataSource = Module ?? ModuleDef.Create(),
            Title = FormDef.Title,
        };
    }

    // ● static public
    /// <summary>
    /// Creates a data form context.
    /// </summary>
    /// <param name="FormRegistryName">The form registry name.</param>
    /// <param name="Caller">The caller control.</param>
    /// <returns>The created data form context.</returns>
    static public DataFormContext Create(string FormRegistryName, Control Caller = null)
    {
        return CreateCore(FormRegistryName, FormRegistryName, null, Caller);
    }
    /// <summary>
    /// Creates a data form context.
    /// </summary>
    /// <param name="FormRegistryName">The form registry name.</param>
    /// <param name="Module">The data module to use.</param>
    /// <param name="Caller">The caller control.</param>
    /// <returns>The created data form context.</returns>
    static public DataFormContext Create(string FormRegistryName, DataModule Module, Control Caller = null)
    {
        if (Module == null)
            throw new ArgumentNullException(nameof(Module));

        return CreateCore(FormRegistryName, FormRegistryName, Module, Caller);
    }
    /// <summary>
    /// Creates a data form context.
    /// </summary>
    /// <param name="FormId">The form identifier.</param>
    /// <param name="FormRegistryName">The form registry name.</param>
    /// <param name="Caller">The caller control.</param>
    /// <returns>The created data form context.</returns>
    static public DataFormContext Create(string FormId, string FormRegistryName, Control Caller = null)
    {
        return CreateCore(FormId, FormRegistryName, null, Caller);
    }
 
    /// <summary>
    /// Creates a form context using a supplied data source and the registered form definition.
    /// </summary>
    static public DataFormContext CreateWithDataSource(string FormRegistryName, IDataModule DataSource, Control Caller = null)
    {
        return CreateWithDataSource(FormRegistryName, DataSource, Caller, StaticRegistryItemFinder.Instance);
    }
    /// <summary>
    /// Creates a form context using definitions from the supplied registry finder.
    /// </summary>
    static public DataFormContext CreateWithDataSource(string FormRegistryName, IDataModule DataSource, Control Caller,
        IRegistryItemFinder RegistryFinder)
    {
        ArgumentNullException.ThrowIfNull(DataSource);
        ArgumentNullException.ThrowIfNull(RegistryFinder);
        FormDef Definition = RegistryFinder.FindForm(FormRegistryName)
            ?? throw new KeyNotFoundException($"Form '{FormRegistryName}' was not found.");
        ModuleDef Module = RegistryFinder.FindModule(Definition.Module)
            ?? throw new KeyNotFoundException($"Module '{Definition.Module}' was not found for form '{FormRegistryName}'.");
        return new DataFormContext
        {
            FormId = FormRegistryName,
            ClassName = Definition.ClassName,
            Caller = Caller ?? Ui.MainWindow,
            RegistryName = FormRegistryName,
            FormDef = Definition,
            ModuleDef = Module,
            RegistryFinder = RegistryFinder,
            DataSource = DataSource,
            Title = Definition.Title,
        };
    }

    /// <summary>
    /// Creates or returns the form instance.
    /// </summary>
    /// <returns>The created or existing form instance.</returns>
    public override AppForm CreateForm()
    {
        if (Form == null)
            Form = TypeStore.CreateInstance<DataForm>(ClassName);
        return Form;
    }
    /// <summary>
    /// Shows a data form in a modal dialog.
    /// </summary>
    /// <param name="FormRegistryName">The form registry name.</param>
    /// <param name="StartAction">The first action the form should execute.</param>
    /// <param name="RowId">The optional row identifier.</param>
    /// <param name="Caller">The caller control.</param>
    /// <returns>The data form context after the modal dialog is closed.</returns>
    static public async Task<DataFormContext> ShowFormModal(
        string FormRegistryName,
        DataFormAction StartAction = DataFormAction.List,
        object RowId = null,
        Control Caller = null)
    {
        DataFormContext Context = Create(FormRegistryName, Caller);
        Context.StartAction = StartAction;
        Context.RowId = RowId;
        return await AppFormDialog.ShowModalDataForm(Context);
    }
    
    // ● properties
    /// <summary>
    /// Gets the source of definitions for this form and its reference dialogs.
    /// </summary>
    public IRegistryItemFinder RegistryFinder { get; private init; } = StaticRegistryItemFinder.Instance;
    /// <summary>
    /// The form registration key.
    /// </summary>
    public string RegistryName { get; private set; }
    /// <summary>
    /// The form definition.
    /// </summary>
    public FormDef FormDef { get; private set; }
    /// <summary>
    /// The module definition
    /// </summary>
    public ModuleDef ModuleDef { get; private set; }
    /// <summary>
    /// The created module instance.
    /// </summary>
    public DataModule Module => DataSource as DataModule;
    /// <summary>
    /// Gets or sets the factory for registered remote reference forms in this host.
    /// </summary>
    public Func<string, Task<IDataModule>> ReferenceDataSourceFactory { get; set; }
    /// <summary>
    /// Gets the local or remote source that supplies the form's working data.
    /// </summary>
    public IDataModule DataSource { get; private set; }
    /// <summary>
    /// The created form instance.
    /// </summary>
    public DataForm DataForm => Form as DataForm;

    /// <summary>
    /// The first action the form should execute after initialization.
    /// </summary>
    public DataFormAction StartAction { get; set; } = DataFormAction.List;
    /// <summary>
    /// Opens this instance of the form for viewing only.
    /// </summary>
    public bool ForceReadOnly { get; set; }
    /// <summary>
    /// Form actions the form is not allowed to execute.
    /// </summary>
    public DataFormAction InvalidActions { get; set; } = DataFormAction.None;
    /// <summary>
    /// An optional row id, used mainly when the start action is Edit or Delete.
    /// </summary>
    public object RowId { get; set; }

 
}
