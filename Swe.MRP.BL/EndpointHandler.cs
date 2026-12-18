using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;

namespace Swe.MRP.BL;

public class EndpointHandler
{
    private Dictionary<string, IApiEndpoint> _endpoints { get; } = [];
    private readonly IServiceProvider _services;

    public EndpointHandler(IServiceProvider provider)
    {   
        _services = provider;

        foreach (IApiEndpoint endpoint in provider.GetServices<IApiEndpoint>())
        {
            // We omit version for now, since the provided spec files do not expect it
            //Endpoints[$"/api/v{endpoint.Version}{endpoint.EndpointName}"] = endpoint;

            _endpoints[$"{endpoint.EndpointMethod} /api{endpoint.EndpointName}"] = endpoint;
        }
    }

    public Response Call(string endpointPath, JsonElement urlParams, JsonElement bodyParams, string? authHeader)
    {
        Console.WriteLine(endpointPath);

        if (!endpointPath.Contains("api/"))
            return new Response(404); // No particular api endpoint was called

        if (!_endpoints.TryGetValue(endpointPath, out IApiEndpoint? endpoint))
            return new Response(404, new { error = $"Endpoint {endpointPath} existiert nicht" });

        RequestContext context = new(urlParams, bodyParams);

        string token = "";
        if (authHeader?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true)
            token = authHeader.Substring("Bearer ".Length).Trim();

        if (endpoint.RequiresAuth)
        {
            string? loggednInUsername = Authentication.UserFromToken(token);
            if (loggednInUsername == null)
            {
                return new Response(401, new { error = "Der Token ist nicht gültig!" });
            }

            IUserRepository userRepo = _services.GetRequiredService<IUserRepository>();
            context.AuthenticatedUser = userRepo.GetByName(loggednInUsername);
            if (context.AuthenticatedUser == null)
            {
                return new Response(401, new { error = "Der Benutzer existiert nicht!" });
            }
        }

        return endpoint?.Behaviour(context) ?? new Response(500);
    }

    // this function deserves a summary
    ///<summary> Matches an endpoint like /api/media/1 to /api/media/{mediaId} </summary>
    public string? Match(string requestRaw, out Dictionary<string, string> variables)
    {
        string? bestKey = null;
        Dictionary<string, string> bestVariables = [];
    
        foreach (KeyValuePair<string, IApiEndpoint> endpoint in _endpoints)
        {
            Dictionary<string, string> foundVariables = [];
            
            string[] requestRawSplit = requestRaw.Trim('/').Split('/');
            string[] endpointSplit = endpoint.Key.Trim('/').Split('/');

            if (endpointSplit.Length != requestRawSplit.Length) continue;

            for (int i = 0; i < endpointSplit.Length; i++)
            {
                string part = endpointSplit[i];
                if (!(part.StartsWith('{') && part.EndsWith('}'))) continue;

                // "{mediaId}" -> "mediaId"
                string name = part[1..^1];
                foundVariables[name] = requestRawSplit[i];

                // Swap the value for the placeholder so the strings can match
                requestRawSplit[i] = part;
            }

            if (endpoint.Key.Trim('/') != string.Join("/", requestRawSplit)) continue;

            // Prefer the route with the fewest variables (/media/search over /media/{mediaId})
            // I don't think its required anywhere in the API spec but better safe than sorry
            if (bestKey == null || foundVariables.Count < bestVariables.Count)
            {
                bestKey = endpoint.Key;
                bestVariables = foundVariables;
            }
        }

        variables = bestVariables;
        return bestKey;
    }
}
