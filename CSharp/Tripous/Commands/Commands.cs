/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Registers named commands and provides access-checked execution.
/// </summary>
static public class Commands
{
    // ● private fields
    static readonly object fLock = new();
    static readonly Dictionary<string, Command> fItems = new(StringComparer.OrdinalIgnoreCase);

    // ● static public
    /// <summary>
    /// Registers a command under its definition name and checks the declared execution modes.
    /// </summary>
    static public void Register(Command Command)
    {
        ArgumentNullException.ThrowIfNull(Command);
        CommandDef Definition = Command.Definition;
        Definition.CheckDescriptor();
        if (Definition.IsSync != (Command.ExecuteFunc != null) || Definition.IsAsync != (Command.ExecuteAsyncFunc != null))
            throw new InvalidOperationException($"Command '{Definition.Name}' declares execution modes that do not match its handlers.");

        lock (fLock)
        {
            if (!fItems.TryAdd(Definition.Name, Command))
                throw new InvalidOperationException($"Command '{Definition.Name}' is already registered.");
        }
    }
    /// <summary>
    /// Removes the named command if it is registered.
    /// </summary>
    static public bool Remove(string CommandName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(CommandName);
        lock (fLock)
            return fItems.Remove(CommandName);
    }
    /// <summary>
    /// Finds a registered command by name, or returns null.
    /// </summary>
    static public Command Find(string CommandName)
    {
        if (string.IsNullOrWhiteSpace(CommandName))
            return null;

        lock (fLock)
            return fItems.GetValueOrDefault(CommandName);
    }
    /// <summary>
    /// Gets the command registered under the supplied name.
    /// </summary>
    static public Command Get(string CommandName)
        => Find(CommandName) ?? throw new KeyNotFoundException($"Command '{CommandName}' was not found.");
    /// <summary>
    /// Returns whether the supplied user may access the named command.
    /// Returns false when the command is unregistered.
    /// </summary>
    static public bool CanAccess(string CommandName, AppUser User)
        => Find(CommandName)?.CanAccessUser(User) ?? false;
    /// <summary>
    /// Executes a named command synchronously for the supplied user context.
    /// </summary>
    static public object Execute(string CommandName, UserContext Context)
        => Get(CommandName).Execute(Context);
    /// <summary>
    /// Executes a named command asynchronously for the supplied user context.
    /// </summary>
    static public Task<object> ExecuteAsync(string CommandName, UserContext Context)
        => Get(CommandName).ExecuteAsync(Context);
}
