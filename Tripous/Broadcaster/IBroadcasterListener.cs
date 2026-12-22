/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Represents an object that can receive messages from the <see cref="Broadcaster"/>.
/// </summary>
public interface IBroadcasterListener
{
    // ● public
    /// <summary>
    /// Processes a broadcaster message.
    /// </summary>
    /// <param name="Args">The broadcaster event arguments.</param>
    void ProcessBroadcasterMessage(BroadcasterArgs Args);
}
