using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Tripous;
using Tripous.Data;

namespace Samples.SharedWebLib;

/// <summary>
/// Coordinates first administrator setup and the public status page of the sample APIs.
/// </summary>
static public class WebApiSetup
{
    /// <summary>
    /// Keeps startup routes accessible while ordinary requests wait for the first account.
    /// </summary>
    static public void Map(WebApplication App, string Name, string Title, Func<AppUserAccounts> GetAccounts)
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
            return Show(Request, Name, Title, Info.Step);
        });
    }

    /// <summary>
    /// Describes the next step without exposing any configured values.
    /// </summary>
    static IResult Show(HttpRequest Request, string Name, string Title, StartupStep Step)
    {
        string Status;
        string Instructions;
        if (Step == StartupStep.RequiresConnectionSetup)
        {
            Status = "Database setup required";
            Instructions = $"<p>On the API host, open {Name}.RemApp or {Name}.WebRemApp over local HTTPS and confirm the database connection.</p>";
        }
        else if (Step == StartupStep.RequiresFirstRun)
        {
            Status = "Administrator setup required";
            Instructions = $"<p>On the API host, open {Name}.RemApp or {Name}.WebRemApp over local HTTPS and create the first administrator.</p>";
        }
        else
        {
            Status = "Ready";
            Instructions = $"<p>Open {Name}.RemApp or {Name}.WebRemApp and sign in using the API address below.</p>";
        }

        if (Step != StartupStep.RequiresLogin)
        {
            Instructions += "<p>Complete setup and verify sign-in before making the service public. Refresh this page to check the status.</p>";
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
