using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swe.MRP.BL;
using Swe.MRP.BL.Abstractions.Api;
using static Swe.MRP.BL.EnvReader;

namespace Swe.MRP.BL;

public class MRPServer(string httpUrl, ServiceProvider serviceProvider)
{
    private readonly HttpListener _listener = new();
    private readonly string HttpUrl = httpUrl;
    private Task? _serverTask;
    private readonly EndpointHandler _endpointHandler = serviceProvider.GetRequiredService<EndpointHandler>();

    public void Start()
    {
        _listener.Prefixes.Add(HttpUrl);
        _listener.Start();
        Console.WriteLine($"Server gestartet auf: {HttpUrl}");
        _serverTask = ServerLoop();
    }

    public void WaitForTermination()
    {
        _serverTask?.Wait();
    }

    private async Task ServerLoop()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context = await _listener.GetContextAsync();
            _ = Task.Run(() => HandleResponse(context));
        }
    }

    private static JsonElement ParametersUrl(HttpListenerRequest request, Dictionary<string, string>? additional = null)
    {
        Dictionary<string, string> parameters = [];

        foreach (string? key in request.QueryString.AllKeys)
        {
            if (key == null) continue;
            parameters[key] = request.QueryString[key] ?? "";
        }

        if (additional != null)
        {
            foreach (KeyValuePair<string, string> pair in additional)
            {
                parameters[pair.Key] = pair.Value;
            }
        }

        return JsonSerializer.SerializeToElement(parameters);
    }

    private static JsonElement ParametersBody(HttpListenerRequest request)
    {
        string body = "";
        if (request.HasEntityBody)
        {
            using StreamReader reader = new(request.InputStream, request.ContentEncoding);
            body = reader.ReadToEnd();
        }

        if (string.IsNullOrWhiteSpace(body))
            return JsonSerializer.SerializeToElement(new { });

        try
        {
            using JsonDocument doc = JsonDocument.Parse(body);
            return doc.RootElement.Clone(); // Clone, because doc is disposed at the end of the method
        }
        catch (JsonException)
        {
            Console.WriteLine("WARN: Client hat invalides Body gesendet");
            return JsonSerializer.SerializeToElement(new { });
        }
    }

    private string DebugResponse(JsonElement url, JsonElement body, string? endpointResponse)
    {
        string responseString = $@"
            <style>
                html {{
                    background-color:black;color:white;
                }}
            </style>

            <p>Body: </p>
            <pre>{body}</pre>

            <p>Url Params: </p>
            <pre>{url}</pre>

            <p>Response: </p>
            <pre>{endpointResponse}</pre>
        ";

        return responseString;
    }

    private void HandleResponse(HttpListenerContext context)
    {
        HttpListenerResponse httpResponse = context.Response;
        HttpListenerRequest httpRequest = context.Request;

        string endpointPath = $"{httpRequest.HttpMethod} {httpRequest.Url!.LocalPath}";
        string? apiRequest = _endpointHandler.Match(endpointPath, out Dictionary<string, string> endpointVariables);
        Response response = new(404);

        if (apiRequest != null)
        {
            JsonElement url = ParametersUrl(httpRequest, endpointVariables);
            JsonElement body = ParametersBody(httpRequest);
            response = _endpointHandler.Call(apiRequest, url, body) ?? new Response(404);

            if (EnvReader.GetBool("DEBUG_RESPONSE"))
                Console.WriteLine(DebugResponse(url, body, response.Content));
        }
        

        byte[] responseBuffer = Encoding.UTF8.GetBytes(response.Content);
        httpResponse.ContentLength64 = responseBuffer.Length;
        httpResponse.ContentType = "application/json; charset=utf-8";
        httpResponse.StatusCode = response.StatusCode;

        httpResponse.OutputStream.Write(responseBuffer, 0, responseBuffer.Length);
        httpResponse.Close();
    }
}
