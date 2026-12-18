using System.Text.Json;
using Swe.MRP.BL.Model;

namespace Swe.MRP.BL;

public class RequestContext(JsonElement urlParams, JsonElement bodyParams)
{
    public JsonElement UrlParams { get; set; } = urlParams;
    public JsonElement BodyParams { get; set; } = bodyParams;
    public User? AuthenticatedUser { get; set; } = null;
}
