/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Interactive SQL editor and result viewer control.
/// </summary>
public partial class SqlConsoleControl : UserControl
{
    // ● private fields
    /// <summary>
    /// The toolbar helper.
    /// </summary>
    ToolBar fToolBar;
    /// <summary>
    /// The SQL text history.
    /// </summary>
    SqlConsoleHistory fHistory;
    /// <summary>
    /// Select result counter.
    /// </summary>
    int fSelectCounter;
    /// <summary>
    /// Executed statement counter.
    /// </summary>
    int fStatementCounter;
    /// <summary>
    /// True while SQL text is executing.
    /// </summary>
    bool fExecuting;
    /// <summary>
    /// The editor highlight mode.
    /// </summary>
    HighlightMode fHighlightMode = HighlightMode.SQL;

    // ● private
    void ApplyHighlightMode()
    {
        Highlighters.Apply(edtSql, fHighlightMode);
    }
    void CreateToolBar()
    {
        fToolBar = new ToolBar();
        fToolBar.Panel = pnlToolBar;
        fToolBar.AddButton("arrow_left.png", "Previous", () =>
        {
            fHistory.Prior();
            UpdateToolBar();
        });
        fToolBar.AddButton("arrow_right.png", "Next", () =>
        {
            fHistory.Next();
            UpdateToolBar();
        });
        fToolBar.AddButton("lightning.png", "Execute (F5)", async () => await Execute());
        fToolBar.AddButton("door_out.png", "Close", () => CloseRequested?.Invoke(this, EventArgs.Empty));
        UpdateToolBar();
    }
    void UpdateToolBar()
    {
        if (fToolBar?.Panel == null || fToolBar.Panel.Children.Count < 2)
            return;
        if (fToolBar.Panel.Children[0] is Button PriorButton)
            PriorButton.IsEnabled = !fHistory.Bof;
        if (fToolBar.Panel.Children[1] is Button NextButton)
            NextButton.IsEnabled = !fHistory.Eof;
    }
    void AppendLog(string Text)
    {
        if (string.IsNullOrWhiteSpace(Text))
            return;
        edtLog.Text += Text + Environment.NewLine;
        edtLog.CaretIndex = edtLog.Text.Length;
        LogMessage?.Invoke(this, Text);
    }
    async Task<bool> ConfirmStatement(SqlConsoleStatementItem Statement)
    {
        if (ConfirmExecStatementAsync != null)
            return await ConfirmExecStatementAsync(Statement);
        return true;
    }
    /// <summary>
    /// Executes one statement using the connection captured when the batch started.
    /// </summary>
    async Task ExecuteStatement(SqlConsoleStatementItem Statement, SqlStore Store)
    {
        fStatementCounter++;
        if (Statement.IsSelect)
        {
            fSelectCounter++;
            PleaseWaitDialog WaitDialog = Ui.PleaseWait("Executing SQL SELECT statement...", this.GetOwnerWindow());
            DataTable tblResult;
            try
            {
                tblResult = await Task.Run(() => Store.Select(Statement.SqlText));
            }
            finally
            {
                WaitDialog.CloseDialog();
            }
            GroupGrid Grid = CreateResultGrid(tblResult);
            TabItem Page = new TabItem
            {
                Header = "Result " + fSelectCounter.ToString(CultureInfo.InvariantCulture),
                Content = Grid
            };
            pagerResults.Items.Add(Page);
            pagerResults.SelectedItem = Page;
            AppendLog($@"Statement {fStatementCounter} successfully executed.
Returned rows: {tblResult.Rows.Count}
SQL: {Statement.SqlText.Trim()}
");
        }
        else
        {
            if (!await ConfirmStatement(Statement))
            {
                AppendLog($"Statement {fStatementCounter}: canceled.");
                return;
            }
            PleaseWaitDialog WaitDialog = Ui.PleaseWait("Executing SQL statement...", this.GetOwnerWindow());
            int AffectedRows;
            try
            {
                AffectedRows = await Task.Run(() => Store.ExecSql(Statement.SqlText));
            }
            finally
            {
                WaitDialog.CloseDialog();
            }
            AppendLog($@"Statement {fStatementCounter} successfully executed.
Affected rows: {AffectedRows}
SQL: {Statement.SqlText.Trim()}
");
        }
    }
    GroupGrid CreateResultGrid(DataTable Table)
    {
        GroupGrid Result = new GroupGrid();
        Result.IsReadOnly = true;
        Result.IsToolBarVisible = false;
        Result.IsGroupPanelVisible = true;
        Result.IsFilterPanelVisible = true;
        Result.IsTotalsSummaryVisible = true;
        Result.IsSettingsMenuItemsVisible = false;
        GroupGridBinder.BindGrid(Result, Table.DefaultView, true);
        return Result;
    }

    // ● overridables
    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs Args)
    {
        base.OnPropertyChanged(Args);

        if (Args.Property.Name == nameof(ActualThemeVariant))
            ApplyHighlightMode();
    }

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public SqlConsoleControl()
    {
        InitializeComponent();
        fHistory = new SqlConsoleHistory();
        fHistory.CurrentSqlTextChanged += (Sender, Args) => edtSql.Text = fHistory.CurrentSqlText;
        edtSql.KeyDown += async (Sender, Args) =>
        {
            if (Args.Key == Key.F5)
            {
                Args.Handled = true;
                await Execute();
            }
        };
        ApplyHighlightMode();
        CreateToolBar();
    }

    // ● public
    /// <summary>
    /// Sets the active connection.
    /// </summary>
    /// <param name="ConnectionInfo">The active connection.</param>
    public void SetConnection(DbConnectionInfo ConnectionInfo)
    {
        if (ReferenceEquals(this.ConnectionInfo, ConnectionInfo))
            return;
        this.ConnectionInfo = ConnectionInfo;
        AppendLog(ConnectionInfo != null ? $"Active connection changed to: {ConnectionInfo.Name}" : "Active connection cleared.");
    }
    /// <summary>
    /// Shows SQL text in the editor.
    /// </summary>
    /// <param name="SqlText">The SQL text.</param>
    public void ShowSqlText(string SqlText)
    {
        edtSql.Text = SqlText ?? string.Empty;
        edtSql.Focus();
    }
    /// <summary>
    /// Executes the editor SQL text against a snapshot of the active connection.
    /// Separate independent statements with semicolons. The final semicolon is optional.
    /// </summary>
    public async Task Execute()
    {
        if (fExecuting)
        {
            return;
        }
        if (ConnectionInfo == null)
        {
            AppendLog("No connection selected.");
            return;
        }
        string SqlText = edtSql.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(SqlText))
        {
            return;
        }
        Window Host = TopLevel.GetTopLevel(this) as Window;
        fExecuting = true;
        try
        {
            if (Host != null)
            {
                Host.Closing += PreventHostClose;
            }
            DbConnectionInfo BatchConnection = new()
            {
                Name = ConnectionInfo.Name,
                DbServerType = ConnectionInfo.DbServerType,
                ConnectionString = ConnectionInfo.ConnectionString,
                CommandTimeoutSeconds = ConnectionInfo.CommandTimeoutSeconds,
                TransactionIsolationLevel = ConnectionInfo.TransactionIsolationLevel
            };
            SqlStore Store = new(BatchConnection);
            SqlConsoleHistoryItem Item = fHistory.Add(SqlText, BatchConnection.DbServerType);
            foreach (SqlConsoleStatementItem Statement in Item.SqlStatements)
            {
                await ExecuteStatement(Statement, Store);
            }
        }
        catch (Exception ex)
        {
            AppendLog(ex.Message);
            await MessageBox.Error(ex.Message, this);
        }
        finally
        {
            if (Host != null)
            {
                Host.Closing -= PreventHostClose;
            }
            fExecuting = false;
            UpdateToolBar();
        }
    }

    /// <summary>
    /// Keeps the owning window open during confirmation and execution.
    /// </summary>
    void PreventHostClose(object Sender, WindowClosingEventArgs Args)
    {
        Args.Cancel = true;
    }

    // ● properties
    /// <summary>
    /// Indicates whether a batch is awaiting confirmation or executing.
    /// </summary>
    internal bool IsExecuting
    {
        get
        {
            return fExecuting;
        }
    }
    /// <summary>
    /// Gets the active connection.
    /// </summary>
    public DbConnectionInfo ConnectionInfo { get; private set; }
    /// <summary>
    /// Gets or sets the editor highlight mode.
    /// </summary>
    public HighlightMode HighlightMode
    {
        get => fHighlightMode;
        set
        {
            if (fHighlightMode != value)
            {
                fHighlightMode = value;
                ApplyHighlightMode();
            }
        }
    }
    /// <summary>
    /// Gets or sets the non-select statement confirmation callback.
    /// </summary>
    public Func<SqlConsoleStatementItem, Task<bool>> ConfirmExecStatementAsync { get; set; }

    // ● events
    /// <summary>
    /// Occurs when the control writes a log message.
    /// </summary>
    public event EventHandler<string> LogMessage;
    /// <summary>
    /// Occurs when the user requests closing the SQL console.
    /// </summary>
    public event EventHandler CloseRequested;
}
