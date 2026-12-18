using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;

namespace Swe.MRP.BL.Endpoints;

public class MediaEntryDelete(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;
    public string EndpointName => "/media/{mediaId}";
    public string EndpointMethod => "DELETE";
    public bool RequiresAuth => true;

    public Response Behaviour(RequestContext context)
    {
        if (!context.UrlParams.TryGetProperty("mediaId", out JsonElement idElement)
            || !int.TryParse(idElement.GetString(), out int mediaId))
        {
            return new Response(400, new { error = "Ungültige mediaId" });
        }

        IMediaEntryRepository mediaRepo = services.GetRequiredService<IMediaEntryRepository>();
        if (mediaRepo.GetById(mediaId) == null)
            return new Response(404, new { error = $"Kein Eintrag mit id {mediaId} gefunden" });

        mediaRepo.Delete(mediaId);
        return new Response(200, new { message = $"Löschen von {mediaId} eingeleitet. Versuche doch als nächstes ein /api/media/{mediaId} !" });
    }
}
