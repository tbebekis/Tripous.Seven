/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// AppForm hosting a database explorer and an interactive SQL console.
/// </summary>
[TypeStore]
public partial class DatabaseWorkbenchForm : AppForm
{
    // ● protected
    /// <summary>
    /// Initializes the form controls.
    /// </summary>
    protected override void FormInitialize()
    {
        Explorer.ConnectionSelected += (Sender, Args) => SqlConsole.SetConnection(Args.ConnectionInfo);
        Explorer.SetConnections(Db.Connections.List);
        // An empty tree has no selection change to publish.
        if (Explorer.SelectedConnection == null)
        {
            SqlConsole.SetConnection(null);
        }
        Explorer.OpenSqlRequested += (Sender, Args) => SqlConsole.SetConnection(Args.ConnectionInfo);
        Explorer.SqlTextRequested += (Sender, Args) =>
        {
            SqlConsole.SetConnection(Args.ConnectionInfo);
            SqlConsole.ShowSqlText(Args.SqlText);
        };
        SqlConsole.CloseRequested += (Sender, Args) => CloseForm();
    }

    /// <summary>
    /// Keeps the workbench open until the current batch finishes.
    /// </summary>
    public override bool CanCloseForm()
    {
        return !SqlConsole.IsExecuting && base.CanCloseForm();
    }

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public DatabaseWorkbenchForm()
    {
        InitializeComponent();
    }

    // ● properties
    /// <summary>
    /// Gets the database explorer control.
    /// </summary>
    public DbConnectionExplorerControl ConnectionExplorer => Explorer;
    /// <summary>
    /// Gets the SQL console control.
    /// </summary>
    public SqlConsoleControl InteractiveSql => SqlConsole;
}
