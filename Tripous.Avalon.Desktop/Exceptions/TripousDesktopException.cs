/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Represents errors that occur in Tripous desktop services and UI.
/// </summary>
public class TripousDesktopException : ApplicationException
{
    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="TripousDesktopException"/> class.
    /// </summary>
    public TripousDesktopException() { }
    /// <summary>
    /// Initializes a new instance of the <see cref="TripousDesktopException"/> class.
    /// </summary>
    /// <param name="Message">The error message.</param>
    public TripousDesktopException(string Message) : base(Message) { }
    /// <summary>
    /// Initializes a new instance of the <see cref="TripousDesktopException"/> class.
    /// </summary>
    /// <param name="Message">The error message.</param>
    /// <param name="InnerException">The inner exception.</param>
    public TripousDesktopException(string Message, Exception InnerException) : base(Message, InnerException) { }
}
