using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Swe.MRP.BL;

public class Response(int statusCode, object? body = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public int StatusCode { get; set; } = statusCode;
    public string Content { get; set; } = body == null ? "" : JsonSerializer.Serialize(body, JsonOptions);
}
