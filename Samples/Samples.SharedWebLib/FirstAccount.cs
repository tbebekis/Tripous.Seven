using Microsoft.Extensions.Configuration;
using Tripous.Data;

namespace Samples.SharedWebLib;

/// <summary>
/// Supports optional unattended installation for the sample hosts.
/// </summary>
static public class FirstAccount
{
    /// <summary>
    /// Allows unattended database creation when all first-account settings are supplied.
    /// </summary>
    static public bool HasCredentials(IConfiguration Configuration, string Name)
    {
        IConfigurationSection Settings = Configuration.GetSection($"{Name}:Bootstrap");
        return Settings["UserName"]?.Trim() is { Length: > 0 and <= 64 }
            && Settings["FullName"]?.Trim() is { Length: > 0 and <= 96 }
            && !string.IsNullOrWhiteSpace(Settings["Password"]);
    }

    /// <summary>
    /// Creates the initial administrator only when all settings meet the account requirements.
    /// </summary>
    static public void Bootstrap(IConfiguration Configuration, string Name, AppUserAccounts Accounts)
    {
        Bootstrap(Configuration, Name, (UserName, FullName, Password) =>
        {
            if (!Accounts.HasUsers())
            {
                Accounts.CreateFirstAdministrator(UserName, FullName, Password);
            }
        });
    }
    /// <summary>
    /// Passes valid credentials to the application's first-account setup routine.
    /// </summary>
    static public void Bootstrap(IConfiguration Configuration, string Name, Action<string, string, string> CreateAccount)
    {
        IConfigurationSection Settings = Configuration.GetSection($"{Name}:Bootstrap");
        if (HasCredentials(Configuration, Name))
        {
            CreateAccount(Settings["UserName"], Settings["FullName"], Settings["Password"]);
        }
    }
}
