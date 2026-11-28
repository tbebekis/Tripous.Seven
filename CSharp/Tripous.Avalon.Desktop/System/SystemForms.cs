/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Registers the optional Desktop forms for the system modules selected by the application.
/// </summary>
static public class SystemForms
{
    // ● static public
    /// <summary>
    /// Registers a read-only form backed by the system log module.
    /// </summary>
    static public FormDef RegisterLogForm(ModuleDef Module)
    {
        ArgumentNullException.ThrowIfNull(Module);
        return DesktopRegistry.AddForm("SysLog", TitleKey: "System Log", Module: Module.Name,
            Group: "System", IsReadOnly: true, SecurityLevel: Module.SecurityLevel);
    }
    /// <summary>
    /// Registers a read-only form backed by the application user profile module.
    /// </summary>
    static public FormDef RegisterAppUsersForm(ModuleDef Module)
    {
        ArgumentNullException.ThrowIfNull(Module);
        return DesktopRegistry.AddForm("SysAppUsers", TitleKey: "Application Users", Module: Module.Name,
            Group: "System", IsReadOnly: true, SecurityLevel: Module.SecurityLevel);
    }
    /// <summary>
    /// Registers the standard Desktop forms for the application's system connection.
    /// </summary>
    static public void RegisterForms(string ConnectionName)
    {
        RegisterLogForm(SystemDefs.RegisterLogModule(ConnectionName));
        RegisterAppUsersForm(SystemDefs.RegisterAppUsersModule(ConnectionName));
        ModuleDef Languages = SystemDefs.RegisterLanguagesModule(ConnectionName);
        ModuleDef Company = SystemDefs.RegisterCompanyModule(ConnectionName);
        ModuleDef Configuration = SystemDefs.RegisterConfigModule(ConnectionName);
        ModuleDef NumberSeries = SystemDefs.RegisterNumberSeriesModule(ConnectionName);
        DesktopRegistry.AddForm(Languages.Name, TitleKey: Languages.TitleKey, Module: Languages.Name,
            Group: "System", SecurityLevel: Languages.SecurityLevel);
        DesktopRegistry.AddForm(Company.Name, TitleKey: Company.TitleKey, Module: Company.Name,
            Group: "System", SecurityLevel: Company.SecurityLevel);
        DesktopRegistry.AddForm(Configuration.Name, TitleKey: Configuration.TitleKey, Module: Configuration.Name,
            Group: "Setup", IsReadOnly: true, SecurityLevel: Configuration.SecurityLevel);
        DesktopRegistry.AddForm(NumberSeries.Name, TitleKey: NumberSeries.TitleKey, Module: NumberSeries.Name,
            Group: "Setup", SecurityLevel: NumberSeries.SecurityLevel);
        TypeStore.Register(typeof(ResourceTranslationsForm));
    }
}
