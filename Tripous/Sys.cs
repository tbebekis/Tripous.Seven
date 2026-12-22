/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Provides general application infrastructure helpers.
/// </summary>
static public class Sys
{
    // ● static public
    /// <summary>
    /// Ensures the core library is loaded for application type discovery.
    /// </summary>
    static public void Initialize() { }
    /// <summary>
    /// Returns the release version without build metadata such as the source revision.
    /// </summary>
    static public string GetAssemblyReleaseVersion(Assembly Assembly)
    {
        string Version = Assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return Version?.Split('+', 2)[0] ?? Assembly?.GetName().Version?.ToString();
    }
    /// <summary>
    /// Returns true for null or the database null marker.
    /// </summary>
    static public bool IsNull(object Value) => Value == null || Value == DBNull.Value;
    /// <summary>
    /// Reads an integer-backed Boolean. Null and zero are false, every nonzero integer is true.
    /// Accepts Boolean literals and integer text from controls and filters.
    /// </summary>
    static public bool ToBoolean(object Value)
    {
        if (IsNull(Value))
        {
            return false;
        }
        if (Value is string Text)
        {
            if (bool.TryParse(Text, out bool Flag))
            {
                return Flag;
            }
            return decimal.Parse(Text, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture) != 0;
        }
        return Convert.ToBoolean(Value, System.Globalization.CultureInfo.InvariantCulture);
    }
    /// <summary>
    /// Compares two strings using the invariant culture, ignoring case.
    /// </summary>
    static public bool IsSameText(string A, string B) => A.IsSameText(B);
    /// <summary>
    /// Returns the path of a file in the configured application folder.
    /// </summary>
    static public string GetAppFilePath(string FileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(FileName);
        return Path.Combine(SysConfig.AppFolderPath, FileName);
    }
    /// <summary>
    /// Sends non-empty text to the optional UI log callback.
    /// Callback failures do not interrupt the caller.
    /// </summary>
    static public void UiLog(string Text)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            try { UiLogProc?.Invoke(Text); }
            catch { }
        }
    }
    /// <summary>
    /// Sends an exception to the optional UI and exception log callbacks.
    /// Callback failures do not interrupt the caller or prevent other callbacks.
    /// </summary>
    static public void LogError(Exception Error)
    {
        ArgumentNullException.ThrowIfNull(Error);
        if (UiLogProc != null)
        {
            try { UiLog(DebugMode ? Error.GetErrorTextFull() : Error.Message); }
            catch { UiLog(Error.GetType().FullName); }
        }
        try { LogExceptionProc?.Invoke(Error); }
        catch { }
    }
    /// <summary>
    /// Sends non-empty error text to the optional UI and error log callbacks.
    /// Callback failures do not interrupt the caller or prevent other callbacks.
    /// </summary>
    static public void LogErrorText(string Text)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            UiLog(Text);
            try { LogErrorProc?.Invoke(Text); }
            catch { }
        }
    }
    /// <summary>
    /// Sends non-empty warning text to the optional UI and warning log callbacks.
    /// Callback failures do not interrupt the caller or prevent other callbacks.
    /// </summary>
    static public void LogWarn(string Text)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            UiLog(Text);
            try { LogWarnProc?.Invoke(Text); }
            catch { }
        }
    }
    /// <summary>
    /// Sends non-empty information text to the optional UI and information log callbacks.
    /// Callback failures do not interrupt the caller or prevent other callbacks.
    /// </summary>
    static public void LogInfo(string Text)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            UiLog(Text);
            try { LogInfoProc?.Invoke(Text); }
            catch { }
        }
    }

    // ● properties
    /// <summary>
    /// Gets or sets the file name used to persist global settings for this layer.
    /// </summary>
    static public string SysGlobalSettingsFileName { get; set; } = "SysGlobalSettings.json";
    /// <summary>
    /// Gets the shared observable settings for this layer.
    /// </summary>
    static public SysGlobalSettings Settings { get; } = new();
    /// <summary>
    /// Gets or sets whether detailed diagnostic information is enabled.
    /// </summary>
    static public bool DebugMode
    {
        get => SysConfig.DebugMode;
        set => SysConfig.DebugMode = value;
    }
    /// <summary>
    /// Gets or sets the callback for UI log text.
    /// </summary>
    static public Action<string> UiLogProc { get; set; }
    /// <summary>
    /// Gets or sets the callback for exception logging.
    /// </summary>
    static public Action<Exception> LogExceptionProc { get; set; }
    /// <summary>
    /// Gets or sets the callback for error text logging.
    /// </summary>
    static public Action<string> LogErrorProc { get; set; }
    /// <summary>
    /// Gets or sets the callback for warning text logging.
    /// </summary>
    static public Action<string> LogWarnProc { get; set; }
    /// <summary>
    /// Gets or sets the callback for information text logging.
    /// </summary>
    static public Action<string> LogInfoProc { get; set; }
}
