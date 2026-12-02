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
        Guid Version = typeof(TripousImages).Module.ModuleVersionId;
        EntityTagHeaderValue EntityTag = new($"\"{Version:N}\"");
        return Endpoints.MapGet("/images/toolbar/{FileName}", (HttpContext Context, string FileName) =>
        {
            Stream Image = TripousImages.Open(FileName);
            if (Image == null)
            {
                return Results.NotFound();
            }

            Context.Response.Headers.CacheControl = "public, max-age=0, must-revalidate";
            return Results.Stream(Image, "image/png", entityTag: EntityTag);
        });
    }
}
