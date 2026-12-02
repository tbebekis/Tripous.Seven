/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Displays application commands in a tree view.
/// </summary>
public partial class CommandTreeViewForm : AppForm
{
    /// <summary>
    /// Holds the command tree and the callbacks provided by its host.
    /// </summary>
    sealed record CommandTreeSource
    {
        // ● constructor
        /// <summary>
        /// Initializes a new CommandTreeSource instance.
        /// </summary>
        public CommandTreeSource(
            IEnumerable<CommandDef> Definitions,
            Func<string, bool> CanExecute,
            Func<string, Task> Execute)
        {
            this.Definitions = Definitions;
            this.CanExecute = CanExecute;
            this.Execute = Execute;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(
            out IEnumerable<CommandDef> Definitions,
            out Func<string, bool> CanExecute,
            out Func<string, Task> Execute)
        {
            Definitions = this.Definitions;
            CanExecute = this.CanExecute;
            Execute = this.Execute;
        }

        // ● properties
        /// <summary>
        /// Gets the definitions.
        /// </summary>
        public IEnumerable<CommandDef> Definitions { get; init; }
        /// <summary>
        /// Gets the can execute.
        /// </summary>
        public Func<string, bool> CanExecute { get; init; }
        /// <summary>
        /// Gets the execute.
        /// </summary>
        public Func<string, Task> Execute { get; init; }
    }

    // ● private fields
    /// <summary>
    /// The form toolbar.
    /// </summary>
    ToolBar ToolBar;
    
    // ● private
    /// <summary>
    /// Handles a tree view double-tap and executes the selected command.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The routed event arguments.</param>
    async void tv_DoubleTapped(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        await ExecuteCommand();
    }
 
    /// <summary>
    /// Creates the tree view nodes.
    /// </summary>
    void CreateTreeViewNodes()
    {
        // ----------------------------------------------------------------------
        TreeViewItem CreateFolderNode(string Caption) => Ui.CreateContainerNode(Caption, Tag: null, IconFile: "folder16.png", NegativeMargin: 10);
        // ----------------------------------------------------------------------
        TreeViewItem CreateLeafNode(string Caption, object Tag, string IconFile = "item16.png") => Ui.CreateLeafNode(Caption, Tag: Tag, IconFile: IconFile, NegativeMargin: 10);
        // ----------------------------------------------------------------------
        void AddCommandNode(IList Items, CommandDef Definition)
        {
            if (Definition.Children.Count == 0)
            {
                Items.Add(CreateLeafNode(Definition.Title, Definition, Definition.ImageFileName ?? "item16.png"));
                return;
            }

            TreeViewItem Node = CreateFolderNode(Definition.Title);
            foreach (CommandDef Child in Definition.Children)
                AddCommandNode(Node.Items, Child);
            Items.Add(Node);
        }
        // ----------------------------------------------------------------------

        tv.Items.Clear();

        if (Context.Tag is CommandTreeSource Source)
        {
            foreach (CommandDef Definition in Source.Definitions)
                AddCommandNode(tv.Items, Definition);
        }
    }
    /// <summary>
    /// Executes the selected command.
    /// </summary>
    async Task ExecuteCommand()
    {
        if (tv.SelectedItem is not TreeViewItem { Tag: CommandDef Definition })
            return;

        if (Context.Tag is CommandTreeSource Source && Source.CanExecute(Definition.Name))
            await Source.Execute(Definition.Name);
    }

    /// <summary>
    /// Creates the toolbar.
    /// </summary>
    void CreateToolBar()
    {
        if (ToolBar == null)
        {
            ToolBar = new();
            ToolBar.Panel = pnlToolBar;

            ToolBar.AddButton("arrow_out.png", "Expand", () => tv.ExpandAll(Flag: true) );
            ToolBar.AddButton("arrow_in.png", "Collapse", () => tv.ExpandAll(Flag: false) );
            ToolBar.AddButton("lightning.png", "Execute", async () => await ExecuteCommand());
        }
    }
    
    
    // ● overrides
    /// <summary>
    /// Called in order to initialize the form
    /// </summary>
    protected override void FormInitialize()
    {
        TitleText = "Commands";
        ClosableByUser = false;
        CreateTreeViewNodes();
        CreateToolBar();
        tv.DoubleTapped += tv_DoubleTapped;
    }
 
    /// <summary>
    /// It is called by the OnKeyDown() method. 
    /// <para>Returns true if processes the key</para>
    /// </summary>
    /// <param name="e">The key event arguments.</param>
    /// <returns>True if the key was processed; otherwise, false.</returns>
    protected override bool ProcessKeyDown(KeyEventArgs e)
    {
        return false;
    }
    
    
    // ● construction
    /// <summary>
    /// Initializes a new instance of the <see cref="CommandTreeViewForm"/> class.
    /// </summary>
    public CommandTreeViewForm()
    {
        InitializeComponent();
    }
    
    // ● static
    /// <summary>
    /// Creates a form context for this form.
    /// </summary>
    /// <param name="Definitions">The command definitions to display.</param>
    /// <param name="CanExecute">The host check for command availability.</param>
    /// <param name="Execute">The host command dispatcher.</param>
    /// <returns>The created form context.</returns>
    static public FormContext CreateFormContext(IEnumerable<CommandDef> Definitions, Func<string, bool> CanExecute, Func<string, Task> Execute)
        => FormContext.Create(typeof(CommandTreeViewForm), FormDisplayMode.TabItem, Tag: new CommandTreeSource(Definitions, CanExecute, Execute));
}
