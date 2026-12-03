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
public class CommandRegistry
{
    // ● private fields
    readonly object fLock = new();
    readonly Dictionary<string, Command> fItems = new(StringComparer.OrdinalIgnoreCase);

    // ● public
    /// <summary>
    /// Registers a command under its definition name and checks the declared execution modes.
    /// </summary>
    public void Register(Command Command)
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
    /// Registers an asynchronous command that passes the current user context to its action.
    /// The security level determines which users can access the command.
    /// </summary>
    public CommandDef Register(string Name, string Title, string Icon, CommandPlace PlaceIn,
        Func<UserContext, Task> Action, UserLevel SecurityLevel = UserLevel.None)
    {
        ArgumentNullException.ThrowIfNull(Action);

        CommandDef Definition = new()
        {
            Name = Name, TitleKey = Title, ImageFileName = Icon, PlaceIn = PlaceIn,
            SecurityLevel = SecurityLevel, IsAsync = true,
        };
        return Register(Definition, Action);
    }
    /// <summary>
    /// Binds an asynchronous handler to an existing command definition.
    /// </summary>
    public CommandDef Register(CommandDef Definition, Func<UserContext, Task> Action)
    {
        ArgumentNullException.ThrowIfNull(Action);
        Register(new Command(Definition)
        {
            ExecuteAsyncFunc = async (_, Context) =>
            {
                await Action(Context);
                return null;
            },
        });
        return Definition;
    }
    /// <summary>
    /// Registers a synchronous command backed by a parameterless action.
    /// </summary>
    public CommandDef Register(string Name, string Title, string Icon, CommandPlace PlaceIn, Action Action)
    {
        ArgumentNullException.ThrowIfNull(Action);

        CommandDef Definition = new() { Name = Name, TitleKey = Title, ImageFileName = Icon, PlaceIn = PlaceIn, IsSync = true };
        return Register(Definition, Action);
    }
    /// <summary>
    /// Binds a synchronous handler to an existing command definition.
    /// </summary>
    public CommandDef Register(CommandDef Definition, Action Action)
    {
        ArgumentNullException.ThrowIfNull(Action);
        Register(new Command(Definition)
        {
            ExecuteFunc = (_, _) =>
            {
                Action();
                return null;
            },
        });
        return Definition;
    }
  
    /// <summary>
    /// Creates a group for the specified UI placement using the commands accessible to the current user.
    /// Recreate the group when the current user changes.
    /// </summary>
    public CommandDef CreateGroup(string Name, string Title, CommandPlace PlaceIn, UserContext Context,
        params CommandDef[] Definitions)
    {
        CommandDef Group = new() { Name = Name, TitleKey = Title, PlaceIn = PlaceIn };
        foreach (CommandDef Definition in Definitions)
            if (CanAccess(Definition.Name, Context.CurrentUser))
                Group.Children.Add(Definition);
        return Group;
    }
 
    /// <summary>
    /// Removes the named command if it is registered.
    /// </summary>
    public bool Remove(string CommandName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(CommandName);
        lock (fLock)
            return fItems.Remove(CommandName);
    }
    /// <summary>
    /// Removes all commands from this registry.
    /// Applications can call this method before registering commands for a new user session.
    /// </summary>
    public void Clear()
    {
        lock (fLock)
            fItems.Clear();
    }
    /// <summary>
    /// Finds a registered command by name, or returns null.
    /// </summary>
    public Command Find(string CommandName)
    {
        if (string.IsNullOrWhiteSpace(CommandName))
            return null;

        lock (fLock)
            return fItems.GetValueOrDefault(CommandName);
    }
    /// <summary>
    /// Gets the command registered under the supplied name.
    /// </summary>
    public Command Get(string CommandName)
        => Find(CommandName) ?? throw new KeyNotFoundException($"Command '{CommandName}' was not found.");
 
    /// <summary>
    /// Returns whether the supplied user may access the named command.
    /// Returns false when the command is unregistered.
    /// </summary>
    public bool CanAccess(string CommandName, AppUser User)
        => Find(CommandName)?.CanAccessUser(User) ?? false;
    /// <summary>
    /// Returns whether the supplied user context may execute the named command.
    /// </summary>
    public bool CanExecute(string CommandName, UserContext Context)
        => Find(CommandName)?.CanExecute(Context) ?? false;
    /// <summary>
    /// Executes a named command synchronously for the supplied user context.
    /// </summary>
    public object Execute(string CommandName, UserContext Context)
        => Get(CommandName).Execute(Context);
    /// <summary>
    /// Executes a named command asynchronously for the supplied user context.
    /// </summary>
    public Task<object> ExecuteAsync(string CommandName, UserContext Context)
        => Get(CommandName).ExecuteAsync(Context);
}
