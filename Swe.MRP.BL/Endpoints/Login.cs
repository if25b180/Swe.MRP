using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Endpoints;

public class Login(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;

    public string EndpointName => "/users/login";

    public string EndpointMethod => "POST";

    public Response Behaviour(JsonElement get, JsonElement post)
    {
        if (post.ValueKind != JsonValueKind.Object
            || !post.TryGetProperty("username", out JsonElement usernameElement)
            || !post.TryGetProperty("password", out JsonElement passwordElement))
        {
            return new Response(400, new { error = "Benutzername und Passwort müssen angegeben werden" });
        }

        string username = usernameElement.ToString();
        string password = passwordElement.ToString();

        User user = new()
        {
            Name = username,
            Password = password
        };

        IUserRepository userRepo = services.GetRequiredService<IUserRepository>();
        string? token = userRepo.Login(user);
        return token != null
            ? new Response(200, new { token })
            : new Response(401, new { error = "Falscher/s Benutzernahme oder Passwort" });
    }
}
