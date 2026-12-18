using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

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
        MediaEntry? entry = mediaRepo.GetById(mediaId);
        if (entry == null)
            return new Response(404, new { error = $"Kein Eintrag mit id {mediaId} gefunden" });

        if (entry.OwnerId != context.AuthenticatedUser!.Id)
            return new Response(403, new { error = "Du hast keine Berechtigung diesen Media Entry zu löschen!" });

        mediaRepo.Delete(mediaId);
        return new Response(200, new { message = $"Löschen von {mediaId} eingeleitet. Versuche doch als nächstes ein /api/media/{mediaId} !" });
    }
}
