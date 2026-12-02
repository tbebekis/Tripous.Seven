namespace Tripous;

/// <summary>
/// Identifies the next step before the main application can open.
/// </summary>
public enum StartupStep
{
    /// <summary>The operator must confirm or supply a database connection.</summary>
    RequiresConnectionSetup,
    /// <summary>The host is preparing its database.</summary>
    PreparingDatabase,
    /// <summary>The installation needs its first account.</summary>
    RequiresFirstRun,
    /// <summary>The client must establish a signed-in session.</summary>
    RequiresLogin,
    /// <summary>The authenticated client may open the application.</summary>
    Ready,
}

/// <summary>
/// Describes the next startup step and the languages available for login.
/// </summary>
public sealed record StartupInfo
{
    // ● constructor
    /// <summary>
    /// Initializes a new StartupInfo instance.
    /// </summary>
    public StartupInfo(StartupStep Step, string[] SupportedCultures = null)
    {
        this.Step = Step;
        this.SupportedCultures = SupportedCultures;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out StartupStep Step, out string[] SupportedCultures)
    {
        Step = this.Step;
        SupportedCultures = this.SupportedCultures;
    }

    // ● properties
    /// <summary>
    /// Gets the step.
    /// </summary>
    public StartupStep Step { get; init; }
    /// <summary>
    /// Gets the supported cultures.
    /// </summary>
    public string[] SupportedCultures { get; init; }

    /// <summary>
    /// Indicates whether the current client can finish first-run setup at this host.
    /// </summary>
    public bool CanCreateFirstAccount { get; init; }

    /// <summary>
    /// Indicates whether the client can confirm database setup at this host.
    /// </summary>
    public bool CanSetUpDatabase { get; init; }
    /// <summary>
    /// Provides a suggested host SQLite path when the client must supply a connection.
    /// </summary>
    public string DefaultDatabasePath { get; init; }

    /// <summary>
    /// Resolves the next startup step using the connection, account and sign-in state.
    /// </summary>
    static public StartupInfo Resolve(bool RequiresConnectionSetup, bool? HasUsers, bool SignedIn,
        string[] SupportedCultures = null)
    {
        StartupStep Step = RequiresConnectionSetup ? StartupStep.RequiresConnectionSetup : HasUsers switch
        {
            null => StartupStep.PreparingDatabase,
            false => StartupStep.RequiresFirstRun,
            _ => SignedIn ? StartupStep.Ready : StartupStep.RequiresLogin,
        };
        return new StartupInfo(Step, SupportedCultures);
    }
}
