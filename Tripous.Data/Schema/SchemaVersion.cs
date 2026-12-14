/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Describes one schema version, including structural statements to run after tables
/// are created, such as foreign keys and self-references.
/// </summary>
/// <remarks>
/// Table and view definitions can use portable DDL tokens. The statement lists
/// require SQL ready for the selected provider. Expand any portable DDL in
/// those lists explicitly when registering the version.
/// </remarks>
public class SchemaVersion
{
    // ● internal
    internal Type DefinitionType { get; set; }

    // ● public
    /// <summary>
    /// Checks the version number and each registered table and view descriptor.
    /// </summary>
    public virtual void CheckDescriptor()
    {
        if (Version <= 0)
            throw new InvalidOperationException("A schema version number must be positive.");
        foreach (SchemaItem Item in Tables.Concat(Views))
        {
            if (Item == null)
                throw new InvalidOperationException("A schema item cannot be null.");
            Item.CheckDescriptor();
        }
    }

    // ● properties
    /// <summary>
    /// Gets or sets the schema version number.
    /// </summary>
    public int Version { get; set; }
    /// <summary>
    /// Gets the tables to create in this version.
    /// </summary>
    public List<SchemaItem> Tables { get; } = new();
    /// <summary>
    /// Gets the views to create in this version.
    /// </summary>
    public List<SchemaItem> Views { get; } = new();
    /// <summary>
    /// Gets statements to execute before creating tables and views.
    /// </summary>
    public List<string> StatementsBefore { get; } = new();
    /// <summary>
    /// Gets statements to run after creating the tables and views, before committing the first transaction.
    /// Rollback of structural changes depends on the database engine's DDL transaction behavior.
    /// </summary>
    public List<string> Statements { get; } = new();
    /// <summary>
    /// Gets statements to run in the second transaction, before recording the schema version.
    /// Use this list when a statement requires the first transaction to have committed.
    /// </summary>
    public List<string> StatementsAfter { get; } = new();
}
