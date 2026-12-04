namespace MiniCrm.WebApi;

/// <summary>
/// Shows a short public introduction and startup status for the API host.
/// </summary>
static internal class ApiHomePage
{
    /// <summary>
    /// Renders the landing page for the address used by the browser.
    /// </summary>
    static public IResult Show(HttpRequest Request, AppDb Database)
    {
        AppUserAccounts Accounts = Database.GetAccounts();
        string Status = Accounts == null || !Accounts.HasUsers() ? "Setup required" : "Ready";
        string Address = WebUtility.HtmlEncode($"{Request.Scheme}://{Request.Host}{Request.PathBase}/");
        return Results.Content($$"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Mini CRM Web API</title>
                <style>
                    body {
                        margin: 0;
                        padding: 3rem 1.5rem;
                        background: #eceff1;
                        color: #20262c;
                        font: 1rem/1.6 system-ui, sans-serif;
                    }
                    main {
                        max-width: 34rem;
                        margin-inline: auto;
                    }
                    h1 { margin: 0 0 .75rem; }
                    dl {
                        padding: 1rem 1.25rem;
                        border: 1px solid #c8c8c8;
                        border-radius: .25rem;
                        background: white;
                    }
                    dt { font-weight: 600; }
                    dd { margin: 0 0 .75rem; overflow-wrap: anywhere; }
                    dd:last-child { margin-bottom: 0; }
                </style>
            </head>
            <body>
                <main>
                    <h1>Mini CRM Web API</h1>
                    <p>This service handles sign-in and data operations for the MiniCrm remote clients.</p>
                    <p>To work with customers, contacts and activities, open MiniCrm.RemApp or MiniCrm.WebRemApp.</p>
                    <dl>
                        <dt>API URL</dt>
                        <dd><code>{{Address}}</code></dd>
                        <dt>Status</dt>
                        <dd>{{Status}}</dd>
                    </dl>
                </main>
            </body>
            </html>
            """, "text/html; charset=utf-8");
    }
}
