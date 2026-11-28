/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Registers commands for reusable system forms while letting the application choose their placement.
/// </summary>
static public class SystemCommands
{
    // ● private
    static CommandDef Register(string Name, string Title, string ImageFileName, CommandPlace PlaceIn, UserLevel SecurityLevel,
        Func<UserContext, Task> Execute)
    {
        CommandDef Definition = new()
        {
            Name = Name,
            TitleKey = Title,
            ImageFileName = ImageFileName,
            PlaceIn = PlaceIn,
            SecurityLevel = SecurityLevel,
            IsAsync = true,
        };
        Commands.Register(new Command(Definition)
        {
            ExecuteAsyncFunc = async (_, Context) =>
            {
                await Execute(Context);
                return null;
            },
        });
        return Definition;
    }

    // ● static public
    /// <summary>
    /// Registers a system table command that opens or selects its form in the supplied pager.
    /// </summary>
    static public CommandDef RegisterTable(string FormName, string Title, string ImageFileName, AppFormPagerHandler Pager)
    {
        FormDef Form = DesktopRegistry.Forms.Get(FormName);
        return Register(FormName, Title, ImageFileName, CommandPlace.TreeView, Form.SecurityLevel, Context =>
        {
            AppForm Existing = Pager.FindAppForm(FormName);
            if (Existing != null)
                Existing.SetAsSelectedForm();
            else
            {
                DataModule Module = DataRegistry.CreateModule(Form.Module, Context);
                DataFormContext FormContext = DataFormContext.Create(FormName, Module);
                FormContext.Title = Title;
                FormContext.UserContext = Context;
                Pager.ShowDataForm(FormContext);
            }
            return Task.CompletedTask;
        });
    }
    /// <summary>
    /// Registers the command that opens the resource translation editor.
    /// </summary>
    static public CommandDef RegisterResourceStrings(string ConnectionName, AppFormPagerHandler Pager)
        => Register("ResourceStrings", "ResourceStrings", "language.png", CommandPlace.TreeView, UserLevel.Admin, Context =>
        {
            FormContext Form = FormContext.Create(typeof(ResourceTranslationsForm), FormDisplayMode.TabItem, Tag: ConnectionName);
            Form.Title = "Resource Strings";
            Form.UserContext = Context;
            Pager.ShowAppForm(Form);
            return Task.CompletedTask;
        });
    /// <summary>
    /// Registers the command that opens the application settings dialog for an administrator.
    /// </summary>
    static public CommandDef RegisterConfig(Action ApplySettings)
        => Register("Config", "Config", "setting_tools.png", CommandPlace.ToolBar, UserLevel.Admin, async Context =>
        {
            await ConfigDialog.ShowModal(Context);
            ApplySettings?.Invoke();
        });
}
