namespace Swe.MRP.BL;

public static class EnvReader
{
    public static string GetString(string str)
    {
        return Environment.GetEnvironmentVariable(str) ?? "";
    }

    public static bool GetBool(string str)
    {
        return Environment.GetEnvironmentVariable(str) == "true";
    }
}
