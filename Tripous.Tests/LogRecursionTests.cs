/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Exercises bounded listener feedback without depending on queue timing.
/// </summary>
[Collection("Sys logging")]
public class LogRecursionTests
{
    /// <summary>
    /// Records deliveries and optionally emits a bounded set of follow-up messages.
    /// </summary>
    internal sealed class Listener : Logging.LogListener, IDisposable
    {
        readonly Action<string> fCallback;

        /// <summary>
        /// Registers after the callback is available.
        /// </summary>
        public Listener(Action<string> Callback = null) : base(false)
        {
            fCallback = Callback;
            Register();
        }

        /// <summary>
        /// Gets messages in delivery order.
        /// </summary>
        public List<string> Messages { get; } = new();

        /// <summary>
        /// Deliberately compares all test listeners as equal to exercise reference identity.
        /// </summary>
        public override bool Equals(object Other)
        {
            return Other is Listener;
        }

        /// <summary>
        /// Returns the same hash for all equal listeners.
        /// </summary>
        public override int GetHashCode()
        {
            return typeof(Listener).GetHashCode();
        }

        /// <summary>
        /// Records the entry before invoking the test callback.
        /// </summary>
        public override void ProcessLog(Logging.LogEntry Entry)
        {
            Messages.Add(Entry.Text);
            fCallback?.Invoke(Entry.Text);
        }

        /// <summary>
        /// Removes this test listener.
        /// </summary>
        public void Dispose()
        {
            Unregister();
        }
    }

    /// <summary>
    /// Registration and removal affect only the exact instance.
    /// </summary>
    [Fact]
    public void EqualListenersRegisterAndUnregisterIndependently()
    {
        using (Listener A = new())
        using (Listener B = new())
        {
            A.Register();
            Logging.Logger.Info("both");
            B.Unregister();
            Logging.Logger.Info("remaining");
            Logging.Logger.Flush();
            Assert.Equal(new[] { "both", "remaining" }, A.Messages);
            Assert.Equal(new[] { "both" }, B.Messages);
        }
    }

    /// <summary>
    /// Each branch excludes its own ancestors, even when a listener fails after logging.
    /// </summary>
    [Fact]
    public void NestedMessagesExcludeOnlyTheirOwnPath()
    {
        using (Listener A = new(Text =>
        {
            if (Text == "root" || Text == "B")
            {
                Logging.Logger.Info(Text == "root" ? "A" : "BA");
                throw new InvalidOperationException("Listener A failed");
            }
        }))
        using (Listener B = new(Text =>
        {
            if (Text == "root" || Text == "A")
            {
                Logging.Logger.Info(Text == "root" ? "B" : "AB");
            }
        }))
        using (Listener C = new())
        {
            Logging.Logger.Info("root");
            // Each barrier covers one more generation, even if the worker has not started yet.
            Logging.Logger.Flush();
            Logging.Logger.Flush();
            Logging.Logger.Flush();
            Logging.Logger.Info("independent");
            Logging.Logger.Flush();
            Assert.Equal(new[] { "root", "B", "independent" }, A.Messages);
            Assert.Equal(new[] { "root", "A", "independent" }, B.Messages);
            Assert.Equal(new[] { "root", "A", "B", "AB", "BA", "independent" }, C.Messages);
        }
    }

    /// <summary>
    /// A delayed task inherits its origin. An independent caller can log during delivery.
    /// </summary>
    [Fact]
    public async Task ChildTaskKeepsOriginAndIndependentCallerDoesNot()
    {
        TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource ResumeChild = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task Child = null;
        TimeSpan Timeout = TimeSpan.FromSeconds(5);
        using (Listener A = new(Text =>
        {
            if (Text == "root")
            {
                Child = Task.Run(async () =>
                {
                    await ResumeChild.Task.WaitAsync(Timeout);
                    Logging.Logger.Info("child");
                });
                Entered.SetResult();
                Release.Task.Wait(Timeout);
            }
        }))
        using (Listener B = new())
        {
            Logging.Logger.Info("root");
            try
            {
                await Entered.Task.WaitAsync(Timeout);
                Logging.Logger.Info("parallel");
            }
            finally
            {
                Release.TrySetResult();
            }
            Logging.Logger.Flush();
            ResumeChild.SetResult();
            await Child.WaitAsync(Timeout);
            Logging.Logger.Flush();
            Assert.Equal(new[] { "root", "parallel" }, A.Messages);
            Assert.Equal(new[] { "root", "parallel", "child" }, B.Messages);
        }
    }
}
