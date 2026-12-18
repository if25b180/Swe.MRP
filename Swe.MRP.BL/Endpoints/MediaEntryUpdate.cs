using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Endpoints;

public class MediaEntryUpdate(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;

    public string EndpointName => "/media/{mediaId}";

    public string EndpointMethod => "PUT";
    public bool RequiresAuth => true;

    public Response Behaviour(RequestContext context)
    {
        if (!context.UrlParams.TryGetProperty("mediaId", out JsonElement idElement)
            || !int.TryParse(idElement.GetString(), out int mediaId))
        {
            return new Response(400, new { error = "Ungültige mediaId" });
        }

        MediaEntry? entry = services.GetRequiredService<IMediaEntryRepository>().GetById(mediaId);
        if (entry == null) return new Response(404, new { error = $"Media Entry Id {mediaId} existiert nicht!" });
        if (context.AuthenticatedUser!.Id != entry.OwnerId)
            return new Response(403, new { error = "Du hast keine Berechtigung diesen Media Entry zu bearbeiten!" });


        // Maybe not all parameters have been set in the request
        if (context.BodyParams.TryGetProperty("title", out JsonElement element))
            entry.Title = element.GetString();

        if (context.BodyParams.TryGetProperty("description", out element))
            entry.Description = element.GetString();

        if (context.BodyParams.TryGetProperty("mediaType", out element))
        {
            if (!Enum.TryParse<MediaEntryType>(element.GetString(), ignoreCase: true, out MediaEntryType parsedEnum))
                return new Response(400, new { error = "Konnte mindestens einen Media Type nicht ermitteln. Breche ab." });

            entry.MediaType = parsedEnum;
        }

        if (context.BodyParams.TryGetProperty("releaseYear", out element))
            entry.ReleaseYear = element.GetInt32();

        if (context.BodyParams.TryGetProperty("genres", out element))
        {
            List<string> genres = element
                .EnumerateArray()
                .Select(e => e.ToString())
                .ToList()
            ;

            entry.Genres = genres;
        }

        if (context.BodyParams.TryGetProperty("ageRestriction", out element))
            entry.AgeRestriction = element.GetInt32();

        services.GetRequiredService<IMediaEntryRepository>().Update(mediaId, entry);
        return new Response(200, new { message = $"Update eingeleitet. Versuche doch als nächstes ein /api/media/{mediaId} !" });
    }
}
