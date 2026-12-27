using System.Net;

namespace Tripous.Samples;

/// <summary>
/// Coordinates first administrator setup and the public status page of the sample APIs.
/// </summary>
static internal class WebApiSetup
{
    /// <summary>
    /// Creates the initial administrator only when all settings meet the account requirements.
    /// </summary>
    static public void Bootstrap(IConfiguration Configuration, string Name, AppUserAccounts Accounts)
    {
        IConfigurationSection Settings = Configuration.GetSection($"{Name}:Bootstrap");
        string UserName = Settings["UserName"]?.Trim();
        string FullName = Settings["FullName"]?.Trim();
        string Password = Settings["Password"];
        if (UserName is { Length: > 0 and <= 64 } && FullName is { Length: > 0 and <= 96 }
            && !string.IsNullOrWhiteSpace(Password) && !Accounts.HasUsers())
        {
            Accounts.CreateFirstAdministrator(UserName, FullName, Password);
        }
    }

    /// <summary>
    /// Keeps startup routes accessible while ordinary requests wait for the first account.
    /// </summary>
    static public void Map(WebApplication App, string Name, string Title, Func<AppUserAccounts> GetAccounts, bool LocalSetup)
    {
        // Once setup completes, avoid counting users on every API request.
        bool Ready = false;
        App.Use(async (Context, Next) =>
        {
            PathString Path = Context.Request.Path;
            if (Path.StartsWithSegments("/api") && !Path.StartsWithSegments("/api/startup")
                && !Volatile.Read(ref Ready))
            {
                if (GetAccounts()?.HasUsers() != true)
                {
                    Context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return;
                }
                Volatile.Write(ref Ready, true);
            }
            await Next(Context);
        });

        App.MapGet("/", (HttpRequest Request) =>
        {
            AppUserAccounts Accounts = GetAccounts();
            StartupInfo Info = StartupInfo.Resolve(Accounts == null, Accounts?.HasUsers(), false);
            return Show(Request, Name, Title, Info.Step, LocalSetup);
        });
    }

    /// <summary>
    /// Describes the next step without exposing any configured values.
    /// </summary>
    static IResult Show(HttpRequest Request, string Name, string Title, StartupStep Step, bool LocalSetup)
    {
        string Status;
        string Instructions;
        if (Step == StartupStep.RequiresConnectionSetup)
        {
            Status = "Database setup required";
            Instructions = LocalSetup
                ? $"<p>Open {Name}.RemApp on the API host and follow the database setup prompts.</p>"
                : $"""
                    <p>Ask the server administrator to configure the database on the API host.</p>
                    <ol>
                        <li>Set <code>ConnectionStrings__{Name}</code> to the database connection string.</li>
                        <li>For a provider other than SQLite, set <code>{Name}__DbServerType</code> to the provider name.</li>
                        <li>Restart the API and refresh this page.</li>
                    </ol>
                    """;
        }
        else if (Step == StartupStep.RequiresFirstRun)
        {
            Status = "Administrator setup required";
            Instructions = LocalSetup
                ? $"<p>Open {Name}.RemApp on the API host and follow the prompts to create the first administrator.</p>"
                : $"""
                    <p>Ask the server administrator to set these environment variables on the API host for the first account.</p>
                    <ul>
                        <li><code>{Name}__Bootstrap__UserName</code> (up to 64 characters)</li>
                        <li><code>{Name}__Bootstrap__FullName</code> (up to 96 characters)</li>
                        <li><code>{Name}__Bootstrap__Password</code></li>
                    </ul>
                    <p>All three values are required. Restart the API and refresh this page.
                    Once the status is Ready, remove the bootstrap settings and restart the API.</p>
                    """;
        }
        else
        {
            Status = "Ready";
            Instructions = $"<p>Open {Name}.RemApp or {Name}.WebRemApp and sign in using the API address below.</p>";
        }

        string Address = WebUtility.HtmlEncode($"{Request.Scheme}://{Request.Host}{Request.PathBase}/");
        string Color = Step == StartupStep.RequiresLogin ? "#15634a" : "#915000";
        return Results.Content($$"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{{Title}} Web API | {{Status}}</title>
                <style>
                    body {
                        margin: 0;
                        padding: 8vh 1.25rem;
                        background: #f0f4f7;
                        color: #233446;
                        font: 1rem/1.6 system-ui, sans-serif;
                    }
                    main { max-width: 39rem; margin-inline: auto; overflow-wrap: anywhere; }
                    h1 { font-size: 1.25rem; font-weight: 600; }
                    section {
                        padding: clamp(1rem, 4vw, 2rem);
                        border: 1px solid #d5dfe6;
                        border-top: 4px solid {{Color}};
                        border-radius: .5rem;
                        background: white;
                    }
                    h2 { margin: 0; color: {{Color}}; line-height: 1.3; }
                    ul, ol { padding-left: 1.4rem; }
                    li + li { margin-top: .5rem; }
                    code { font-size: .92em; background: #edf2f6; padding: .15em .3em; }
                    footer { border-top: 1px solid #d5dfe6; padding-top: 1rem; }
                </style>
            </head>
            <body>
                <main>
                    <h1>{{Title}} Web API</h1>
                    <section>
                        <h2>{{Status}}</h2>
                        {{Instructions}}
                        <footer>API URL <code>{{Address}}</code></footer>
                    </section>
                </main>
            </body>
            </html>
            """, "text/html; charset=utf-8");
    }
}
