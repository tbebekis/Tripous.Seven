/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Describes a command or command group independently of its registered handlers.
/// </summary>
public class CommandDef : BaseDef
{
    // ● public
    /// <summary>
    /// Validates the command and its child definitions.
    /// </summary>
    public override void CheckDescriptor()
    {
        base.CheckDescriptor();
        if ((PlaceIn & ~(CommandPlace.Menu | CommandPlace.ToolBar | CommandPlace.TreeView)) != 0)
            throw new InvalidOperationException($"Command '{Name}' has an invalid placement.");
        if (!Enum.IsDefined(DisplayMode))
        {
            throw new InvalidOperationException($"Command '{Name}' has an invalid display mode.");
        }
        Children.CheckDescriptors();
    }
    /// <summary>
    /// Returns whether the definition declares a synchronous or asynchronous execution mode.
    /// </summary>
    public bool CanExecute() => IsSync || IsAsync;

    // ● properties
    /// <summary>
    /// Gets or sets the image file used to display the command.
    /// </summary>
    public string ImageFileName { get; set; }
    /// <summary>
    /// Gets or sets the target form name.
    /// </summary>
    public string Form { get; set; }
    /// <summary>
    /// Gets or sets the target page name.
    /// </summary>
    public string Page { get; set; }
    /// <summary>
    /// Gets or sets the group in which the command appears.
    /// </summary>
    public string Group { get; set; }
    /// <summary>
    /// Gets or sets how the command opens its target form.
    /// </summary>
    public CommandDisplayMode DisplayMode { get; set; } = CommandDisplayMode.TabPage;
    /// <summary>
    /// Gets or sets whether the command supports synchronous execution.
    /// </summary>
    public bool IsSync { get; set; }
    /// <summary>
    /// Gets or sets whether the command supports asynchronous execution.
    /// </summary>
    public bool IsAsync { get; set; }
    /// <summary>
    /// Gets or sets whether the command is displayed as a toggle.
    /// </summary>
    public bool IsToggle { get; set; }
    /// <summary>
    /// Gets or sets the access level required to execute the command.
    /// </summary>
    public UserLevel SecurityLevel
    {
        get;
        set
        {
            field = UserLevels.Check(value);
        }
    }
    /// <summary>
    /// Gets or sets the child command definitions.
    /// </summary>
    public DefList<CommandDef> Children
    {
        get => field ??= new();
        set => field = value;
    }
    /// <summary>
    /// Gets or sets the UI surfaces on which this command may appear.
    /// </summary>
    public CommandPlace PlaceIn { get; set; }
}
