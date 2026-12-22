/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */


namespace Tripous.Data;

/// <summary>
/// Represents a business rule violation whose message can be displayed to the user.
/// </summary>
public class TripousBusinessException : ApplicationException
{
    // ● constructor
    /// <summary>
    /// Constructor
    /// </summary>
    public TripousBusinessException() { }
    /// <summary>
    /// Constructor
    /// </summary>
    public TripousBusinessException(string Message) : base(Message) { }
    /// <summary>
    /// Constructor
    /// </summary>
    public TripousBusinessException(string Message, Exception InnerException) : base(Message, InnerException) { }
}
