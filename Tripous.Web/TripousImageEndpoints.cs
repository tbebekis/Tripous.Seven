using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace Tripous.Web;

/// <summary>
/// Serves the common toolbar icons embedded in the Tripous assembly.
/// </summary>
static public class TripousImageEndpoints
{
    /// <summary>
    /// Maps the toolbar image URL used by the TripousJS WebDesk.
    /// </summary>
    static public IEndpointConventionBuilder MapTripousImages(this IEndpointRouteBuilder Endpoints)
    {
        RouteGroupBuilder Group = Endpoints.MapGroup("/images/toolbar");
        Group.MapGet("/{FileName}", (HttpContext Context, string FileName) =>
        {
            return GetImage(Context, FileName, false);
        });
        Group.MapGet("/dark/{FileName}", (HttpContext Context, string FileName) =>
        {
            return GetImage(Context, FileName, true);
        });
        return Group;
    }
    /// <summary>
    /// Serves one palette with a separate validator for each representation.
    /// </summary>
    static IResult GetImage(HttpContext Context, string FileName, bool Dark)
    {
        Stream Image = TripousImages.Open(FileName, Dark);
        if (Image == null)
        {
            return Results.NotFound();
        }

        Guid Version = typeof(TripousImages).Module.ModuleVersionId;
        EntityTagHeaderValue EntityTag = new($"\"{Version:N}-{Dark}\"");
        Context.Response.Headers.CacheControl = "public, max-age=0, must-revalidate";
        return Results.Stream(Image, "image/png", entityTag: EntityTag);
    }
}
