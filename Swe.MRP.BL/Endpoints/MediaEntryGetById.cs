using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Endpoints;

public class MediaEntryGetById(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;

    public string EndpointName => "/media/{mediaId}";

    public string EndpointMethod => "GET";

    public Response Behaviour(JsonElement urlParams, JsonElement bodyParams)
    {
        if (!urlParams.TryGetProperty("mediaId", out JsonElement idElement)
            || !int.TryParse(idElement.GetString(), out int mediaId))
        {
            return new Response(400, "Ungültige mediaId");
        }

        Console.WriteLine(mediaId);
        MediaEntry? entry = services.GetRequiredService<IMediaEntryRepository>().GetById(mediaId);
        return entry != null
            ? new Response(200, entry.GetString())
            : new Response(404, $"Kein Eintrag mit id {mediaId} gefunden");
    }
}
