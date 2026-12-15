namespace Swe.MRP.BL;

public class Response(int statusCode, string? content = null)
{
    public int StatusCode { get; set; } = statusCode;
    public string Content { get; set; } = content ?? "";
}
