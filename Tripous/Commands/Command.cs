/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Executes a command definition using handlers supplied by the application.
/// </summary>
public class Command
{
    // ● constructor
    /// <summary>
    /// Associates the runtime command with its serializable definition.
    /// </summary>
    public Command(CommandDef Definition)
        => this.Definition = Definition ?? throw new ArgumentNullException(nameof(Definition));

    // ● internal
    /// <summary>
    /// Returns whether the user meets the required access level.
    /// </summary>
    internal bool CanAccessUser(AppUser User)
    {
        UserLevel Level = User?.UserLevel ?? UserLevel.None;
        if ((Level & UserLevel.Admin) != 0)
            Level |= UserLevel.User;
        if ((Level & UserLevel.User) != 0)
            Level |= UserLevel.Guest;
        return (Level & UserLevel.God) != 0 || (Level & Definition.SecurityLevel) == Definition.SecurityLevel;
    }

    // ● public
    /// <summary>
    /// Returns whether the host's current user meets the required access level.
    /// </summary>
    public bool CanAccess(UserContext Context) => CanAccessUser(Context?.CurrentUser);
    /// <summary>
    /// Returns whether the current user has access and the command is available.
    /// </summary>
    public bool CanExecute(UserContext Context)
        => Definition.CanExecute() && CanAccess(Context) && (CanExecuteFunc?.Invoke(this, Context) ?? true);
    /// <summary>
    /// Executes the synchronous handler for the supplied context.
    /// </summary>
    public object Execute(UserContext Context)
    {
        if (!CanAccess(Context))
            throw new UnauthorizedAccessException($"Access denied to command '{Definition.Name}'.");
        if (!Definition.IsSync || ExecuteFunc == null)
            throw new InvalidOperationException($"Command '{Definition.Name}' cannot execute synchronously. Use ExecuteAsync for an asynchronous command.");
        return (CanExecuteFunc?.Invoke(this, Context) ?? true) ? ExecuteFunc(this, Context) : null;
    }
    /// <summary>
    /// Executes the asynchronous handler or falls back to the synchronous handler.
    /// </summary>
    public async Task<object> ExecuteAsync(UserContext Context)
    {
        if (!CanAccess(Context))
            throw new UnauthorizedAccessException($"Access denied to command '{Definition.Name}'.");
        if (Definition.IsAsync && ExecuteAsyncFunc != null)
            return (CanExecuteFunc?.Invoke(this, Context) ?? true) ? await ExecuteAsyncFunc(this, Context) : null;
        return Execute(Context);
    }

    // ● properties
    /// <summary>
    /// Gets the serializable descriptor for the command.
    /// </summary>
    public CommandDef Definition { get; }
    /// <summary>
    /// Gets the optional check that determines whether the command is currently available.
    /// </summary>
    public Func<Command, UserContext, bool> CanExecuteFunc { get; init; }
    /// <summary>
    /// Gets the synchronous execution handler.
    /// </summary>
    public Func<Command, UserContext, object> ExecuteFunc { get; init; }
    /// <summary>
    /// Gets the asynchronous execution handler.
    /// </summary>
    public Func<Command, UserContext, Task<object>> ExecuteAsyncFunc { get; init; }
}
