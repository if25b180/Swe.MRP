using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL.Abstractions.Api;
using Swe.MRP.BL.Abstractions.Repository;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Endpoints;

public class Register(IServiceProvider services) : IApiEndpoint
{
    public int Version => 1;
    public string EndpointName => "/users/register";

    public string EndpointMethod => "POST";

    public Response Behaviour(JsonElement urlParams, JsonElement post)
    {
        string? username = null, password = null;
        if (post.ValueKind == JsonValueKind.Object)
        {
            if (post.TryGetProperty("username", out JsonElement usernameElement))
                username = usernameElement.GetString();
            if (post.TryGetProperty("password", out JsonElement passwordElement))
                password = passwordElement.GetString();
        }

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return new Response(400, new { error = "Benutzername und Passwort müssen angegeben werden" });

        User user = new()
        {
            Name = username,
            Password = password
        };

        IUserRepository userRepo = services.GetRequiredService<IUserRepository>();
        userRepo.Register(user);

        return new Response(201, new { message = "Benutzer registriert" });
    }
}
