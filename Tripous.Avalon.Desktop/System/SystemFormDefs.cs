/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides optional definitions for the standard desktop system forms.
/// The application selects the forms and supplies their modules.
/// </summary>
static public class SystemFormDefs
{
    // ● private
    static FormDef RegisterTable(ModuleDef Module, string Name, string Group, bool IsReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(Module);
        return DesktopRegistry.AddForm(Name, TitleKey: Module.TitleKey, Module: Module.Name,
            Group: Group, IsReadOnly: IsReadOnly, SecurityLevel: Module.SecurityLevel);
    }

    // ● static public
    /// <summary>
    /// Registers the read-only system log form.
    /// </summary>
    static public FormDef RegisterSysLog(ModuleDef Module) => RegisterTable(Module, "SysLog", "System", IsReadOnly: true);
    /// <summary>
    /// Registers the application user profile editor.
    /// </summary>
    static public FormDef RegisterAppUsers(ModuleDef Module)
    {
        FormDef Form = RegisterTable(Module, "SysAppUsers", "System");
        Form.ClassName = typeof(SysAppUsersForm).FullName;
        return Form;
    }
    /// <summary>
    /// Registers the language maintenance form.
    /// </summary>
    static public FormDef RegisterLanguages(ModuleDef Module)
    {
        FormDef Form = RegisterTable(Module, "SysLang", "System");
        Form.ClassName = typeof(SysLanguagesForm).FullName;
        return Form;
    }
    /// <summary>
    /// Registers the company maintenance form.
    /// </summary>
    static public FormDef RegisterCompany(ModuleDef Module) => RegisterTable(Module, "SysCompany", "System");
    /// <summary>
    /// Registers the read-only configuration table viewer.
    /// </summary>
    static public FormDef RegisterSysConfig(ModuleDef Module) => RegisterTable(Module, "SysConfig", "Setup", IsReadOnly: true);
    /// <summary>
    /// Registers the number series maintenance form.
    /// </summary>
    static public FormDef RegisterNumberSeries(ModuleDef Module) => RegisterTable(Module, "SysNumberSeries", "Setup");
}
