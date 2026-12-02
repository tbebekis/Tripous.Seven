/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests command declarations, registry execution and access checks.
/// </summary>
public class CommandTests
{
    // ● public
    /// <summary>
    /// Persists placement, modes and child definitions as JSON.
    /// </summary>
    [Fact]
    public void DefinitionRoundTrips()
    {
        CommandDef Definition = new()
        {
            Name = "Sales",
            Page = "Main",
            PlaceIn = CommandPlace.Menu | CommandPlace.TreeView,
        };
        Definition.Children.Add(new CommandDef
        {
            Name = "Sales.Order.Open",
            Form = "SalesOrder",
            ImageFileName = "order.png",
            IsSync = true,
            IsAsync = true,
            IsToggle = true,
            SecurityLevel = UserLevel.Admin,
        });

        CommandDef Copy = Json.Deserialize<CommandDef>(Json.Serialize(Definition));
        Copy.CheckDescriptor();
        Assert.Equal("Main", Copy.Page);
        Assert.Equal(Definition.PlaceIn, Copy.PlaceIn);
        CommandDef Child = Assert.Single(Copy.Children);
        Assert.Equal("Sales.Order.Open", Child.Name);
        Assert.Equal("SalesOrder", Child.Form);
        Assert.Equal("order.png", Child.ImageFileName);
        Assert.False(Copy.CanExecute());
        Assert.True(Child.CanExecute());
        Assert.True(Child.IsSync && Child.IsAsync && Child.IsToggle);
        Assert.Equal(UserLevel.Admin, Child.SecurityLevel);
    }
    /// <summary>
    /// Dispatches both modes and checks user access before invoking handlers.
    /// </summary>
    [Fact]
    public async Task RegistryDispatchesWithHostContext()
    {
        CommandRegistry Registry = new();
        string Name = $"Tests.Registry.{Guid.NewGuid():N}";
        UserContext Admin = new(new AppUser { UserLevel = UserLevel.Admin });
        UserContext User = new(new AppUser { UserLevel = UserLevel.User });
        int Checks = 0;
        Command Command = new(new CommandDef { Name = Name, IsSync = true, IsAsync = true, SecurityLevel = UserLevel.Admin })
        {
            CanExecuteFunc = (_, Context) => { Checks++; return ReferenceEquals(Context, Admin); },
            ExecuteFunc = (_, Context) => Context,
            ExecuteAsyncFunc = (_, Context) => Task.FromResult<object>(Context.CurrentUser),
        };
        Registry.Register(Command);
        try
        {
            Assert.True(Registry.CanAccess(Name.ToUpperInvariant(), Admin.CurrentUser));
            Assert.False(Registry.CanAccess(Name, User.CurrentUser));
            Assert.False(Registry.CanAccess(Name, null));
            Assert.False(Registry.CanAccess(Name + ".Missing", Admin.CurrentUser));
            Assert.Throws<UnauthorizedAccessException>(() => Registry.Execute(Name, User));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Registry.ExecuteAsync(Name, User));
            Assert.Equal(0, Checks);
            Assert.Same(Admin, Registry.Execute(Name.ToUpperInvariant(), Admin));
            Assert.Same(Admin.CurrentUser, await Registry.ExecuteAsync(Name, Admin));
            Assert.Equal(2, Checks);
            Assert.Throws<InvalidOperationException>(() => Registry.Register(Command));
        }
        finally
        {
            Registry.Remove(Name);
        }
    }
    /// <summary>
    /// Validates declared modes and falls back to sync only through the async entry point.
    /// </summary>
    [Fact]
    public async Task ValidatesModesAndFallsBackToSync()
    {
        CommandRegistry Registry = new();
        string Name = $"Tests.Registry.{Guid.NewGuid():N}";
        Assert.Throws<InvalidOperationException>(() => Registry.Register(new Command(new CommandDef { Name = Name, IsSync = true })));
        Command Sync = new(new CommandDef { Name = Name, IsSync = true }) { ExecuteFunc = (_, _) => "sync" };
        Command Async = new(new CommandDef { Name = Name + ".Async", IsAsync = true }) { ExecuteAsyncFunc = (_, _) => Task.FromResult<object>("async") };
        Registry.Register(Sync);
        Registry.Register(Async);
        try
        {
            Assert.True(Sync.Definition.CanExecute());
            Assert.True(Async.Definition.CanExecute());
            Assert.True(Registry.CanAccess(Name, null));
            Assert.Equal("sync", await Registry.ExecuteAsync(Name, null));
            Assert.Throws<InvalidOperationException>(() => Registry.Execute(Async.Definition.Name, null));
            Assert.Equal("async", await Registry.ExecuteAsync(Async.Definition.Name, null));
        }
        finally
        {
            Registry.Remove(Sync.Definition.Name);
            Registry.Remove(Async.Definition.Name);
        }
    }
    /// <summary>
    /// Allows two hosts to bind the same definition to independent handlers.
    /// </summary>
    [Fact]
    public void HostRegistriesAreIndependent()
    {
        CommandDef Definition = new() { Name = "System.Log", IsSync = true, Form = "SysLog", Page = "SystemLog" };
        CommandRegistry Desktop = new();
        CommandRegistry Web = new();
        Desktop.Register(new Command(Definition) { ExecuteFunc = (Command, Context) => Command.Definition.Form });
        Web.Register(new Command(Definition) { ExecuteFunc = (Command, Context) => Command.Definition.Page });
        Assert.True(Desktop.CanExecute(Definition.Name, null));
        Assert.Equal("SysLog", Desktop.Execute(Definition.Name, null));
        Assert.Equal("SystemLog", Web.Execute(Definition.Name, null));
        Assert.True(Desktop.Remove(Definition.Name));
        Assert.False(Desktop.CanExecute(Definition.Name, null));
        Assert.True(Web.CanExecute(Definition.Name, null));
    }
}
