namespace SyriaShop.Api;

public static class EnvFileLocator
{
    public const string OverrideVariable = "SYRIASHOP_ENV_FILE";

    public static string? Locate()
    {
        var overridePath = Environment.GetEnvironmentVariable(OverrideVariable);

        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        var directory = AppContext.BaseDirectory;

        for (var depth = 0; depth < 8 && directory is not null; depth++)
        {
            var direct = Path.Combine(directory, ".env");

            if (File.Exists(direct))
            {
                return direct;
            }

            var sourceLayout = Path.Combine(directory, "src", "SyriaShop.Api", ".env");

            if (File.Exists(sourceLayout))
            {
                return sourceLayout;
            }

            directory = Path.GetDirectoryName(directory);
        }

        return null;
    }
}
