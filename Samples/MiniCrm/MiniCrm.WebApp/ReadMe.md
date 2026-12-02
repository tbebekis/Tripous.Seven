# MiniCrm.WebApp

ASP.NET Core MVC host for the direct MiniCrm web sample. It references
`MiniCrm.Lib` for the application data layer and the sibling
`TripousJS/TripousJS.Assets` project for its browser assets.

## Startup page

The browser opens `Home/Startup` through the default route. This dedicated
page is the web equivalent of the desktop `StartupMainWindow`. It presents
the application title and startup status before the signed-in workspace. The
same convention will apply to `MiniCrm.WebRemApp`.

Open `Tripous.Seven.slnx` in Rider and run the `MiniCrm.WebApp` launch profile.
Keep the `TripousJS` and `Tripous.Seven` repositories as sibling directories.
The Razor layout loads the shared scripts and styles from
`/_content/TripousJS/`.

The current project establishes the host and startup page. Database
initialization, login and the customer workspace are follow-up work.
