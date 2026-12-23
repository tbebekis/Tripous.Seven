/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides thread-safe logging to a text box.
/// </summary>
public static class LogBox
{
    // ● private fields
    /// <summary>
    /// The separator line text.
    /// </summary>
    private const string SLine = "-------------------------------------------------------------------";
    /// <summary>
    /// The synchronization lock.
    /// </summary>
    static readonly object fLock = new();
    /// <summary>
    /// The pending log text buffer.
    /// </summary>
    static readonly StringBuilder fBuffer = new();
    /// <summary>
    /// The target text box.
    /// </summary>
    static TextBox fBox;
    /// <summary>
    /// True when a flush operation has been posted to the UI thread.
    /// </summary>
    static bool fFlushPosted;
    /// <summary>
    /// True when the next flush must replace the displayed text with the buffer.
    /// </summary>
    static bool fClearPending;
    /// <summary>
    /// The maximum number of characters kept in the text box.
    /// </summary>
    static int fMaxLength = 200000;

    // ● private
    /// <summary>
    /// Applies the pending clear and subsequent writes together on the UI thread.
    /// </summary>
    static void Flush()
    {
        string Text;
        bool Replace;
        lock (fLock)
        {
            Replace = fClearPending;
            fClearPending = false;
            Text = fBuffer.ToString();
            fBuffer.Clear();
            fFlushPosted = false;
        }

        fBox.Text = Replace ? Text : fBox.Text + Text;
        if (fBox.Text.Length > fMaxLength)
        {
            fBox.Text = fBox.Text.Substring(fBox.Text.Length - fMaxLength);
        }
        fBox.CaretIndex = fBox.Text?.Length ?? 0;
    }
    /// <summary>
    /// The core logging method. Thread-safe implementation for Avalonia.
    /// </summary>
    /// <param name="Text">The text to log.</param>
    /// <param name="Clear">True to discard all text preceding this request.</param>
    static void Log(string Text, bool Clear = false)
    {
        if (fBox == null || (!Clear && string.IsNullOrEmpty(Text)))
        {
            return;
        }

        lock (fLock)
        {
            if (Clear)
            {
                fBuffer.Clear();
                fClearPending = true;
            }
            fBuffer.Append(Text);
            if (fFlushPosted)
            {
                return;
            }

            fFlushPosted = true;
        }

        Dispatcher.UIThread.Post(Flush, DispatcherPriority.Background);
    }

    // ● static public
    /// <summary>
    /// Initializes this class.
    /// </summary>
    /// <param name="Box">The target text box.</param>
    static public void Initialize(TextBox Box)
    {
        fBox ??= Box;
    }
    /// <summary>
    /// Clears the box in a thread-safe manner.
    /// </summary>
    static public void Clear()
    {
        Log(string.Empty, Clear: true);
    }
    /// <summary>
    /// Appends text in the box, in the last existing text line, if any.
    /// </summary>
    /// <param name="Text">The text to append.</param>
    static public void Append(string Text)
    {
        if (IsInitialized && !string.IsNullOrWhiteSpace(Text))
            Log(Text);
    }
    /// <summary>
    /// Appends a new text line in the box.
    /// </summary>
    /// <param name="Text">The text to append.</param>
    static public void AppendLine(string Text)
    {
        if (!IsInitialized) return;

        string FinalText;
        
        if (string.IsNullOrWhiteSpace(Text))
            FinalText = Environment.NewLine;
        else if (Text == SLine)
            FinalText = Environment.NewLine + Text;
        else
            FinalText = $"{Environment.NewLine}[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {Text} ";

        Log(FinalText);
    }
    /// <summary>
    /// Appends a new text line with serialized data.
    /// </summary>
    /// <param name="Data">The data to serialize and append.</param>
    static public void AppendLine(object Data)
    {
        if (Data != null)
        {
            string JsonText = Json.Serialize(Data);
            AppendLine(JsonText);
        }
    }
    /// <summary>
    /// Appends a new text line with serialized row values.
    /// </summary>
    /// <param name="Row">The data row.</param>
    static public void AppendLine(DataRow Row)
    {
        if (Row != null)
        {
            string JsonText = Json.Serialize(Row.ItemArray);
            AppendLine(JsonText);
        }
    }
    /// <summary>
    /// Appends a new empty text line in the box.
    /// </summary>
    static public void AppendLineEmpty() => AppendLine(string.Empty);
    /// <summary>
    /// Appends a new text line in the box based on an Exception.
    /// </summary>
    /// <param name="ex">The exception.</param>
    static public void AppendLine(Exception ex) => AppendLine(ex.ToString());
    /// <summary>
    /// Appends a separator line in the box.
    /// </summary>
    static public void AppendLine() => AppendLine(SLine);

    // ● properties
    /// <summary>
    /// Returns true if this class has been initialized via Initialize
    /// </summary>
    static public bool IsInitialized => fBox != null;
    /// <summary>
    /// Maximum number of characters kept in the text box.
    /// </summary>
    static public int MaxLength { get => fMaxLength; set => fMaxLength = value; }
}
