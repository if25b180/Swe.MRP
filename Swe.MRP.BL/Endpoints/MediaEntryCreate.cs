using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Endpoints;

public class MediaEntryCreate(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;
    public string EndpointName => "/media";
    public string EndpointMethod => "POST";
    public bool RequiresAuth => true;

    public Response Behaviour(RequestContext context)
    {
        string title = context.BodyParams.GetProperty("title").ToString();
        string description = context.BodyParams.GetProperty("description").ToString();
        int releaseYear = context.BodyParams.GetProperty("releaseYear").GetInt32();
        int ageRestriction = context.BodyParams.GetProperty("ageRestriction").GetInt32();

        List<string> genres = context.BodyParams.GetProperty("genres")
            .EnumerateArray()
            .Select(e => e.ToString())
            .ToList()
        ;

        Enum.TryParse<MediaEntryType>(
            context.BodyParams.GetProperty("mediaType").GetString(),
            ignoreCase: true,
            out MediaEntryType type
        );

        MediaEntry mediaEntry = new()
        {
            MediaType = type,
            Title = title,
            Description = description,
            ReleaseYear = releaseYear,
            AgeRestriction = ageRestriction,
            Genres = genres,
            OwnerId = context.AuthenticatedUser!.Id,
        };

        IMediaEntryRepository mediaRepo = services.GetRequiredService<IMediaEntryRepository>();
        int mediaId = mediaRepo.Create(mediaEntry);

        return mediaId != -1
            ? new Response(201, new { id = mediaId, message = "MediaEntry erstellt" })
            : new Response(500, new { error = "MediaEntry konnte nicht erstellt werden. Siehe Konsole für mehr." });
    }
}
