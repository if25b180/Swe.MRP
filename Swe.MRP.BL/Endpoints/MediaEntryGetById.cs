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
    public bool RequiresAuth => true;

    public Response Behaviour(RequestContext context)
    {
        if (!context.UrlParams.TryGetProperty("mediaId", out JsonElement idElement)
            || !int.TryParse(idElement.GetString(), out int mediaId))
        {
            return new Response(400, new { error = "Ungültige mediaId" });
        }

        Console.WriteLine(mediaId);
        MediaEntry? entry = services.GetRequiredService<IMediaEntryRepository>().GetById(mediaId);
        return entry != null
            ? new Response(200, entry)
            : new Response(404, new { error = $"Kein Eintrag mit id {mediaId} gefunden" });
    }
}
