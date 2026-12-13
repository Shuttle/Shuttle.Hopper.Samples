namespace Orders.Hosting;

public static class HostConfiguration
{
    /// <summary>
    ///     Returns the path to the `appsettings.json` file in the folder named by the `CONFIGURATION_FOLDER` environment
    ///     variable (set to `.` in each project's `launchSettings.json`).
    /// </summary>
    public static string GetAppSettingsPath()
    {
        var configurationFolder = Environment.GetEnvironmentVariable("CONFIGURATION_FOLDER");

        if (string.IsNullOrEmpty(configurationFolder))
        {
            throw new ApplicationException("Environment variable `CONFIGURATION_FOLDER` has not been set.");
        }

        var appsettingsPath = Path.Combine(configurationFolder, "appsettings.json");

        if (!File.Exists(appsettingsPath))
        {
            throw new ApplicationException($"File '{appsettingsPath}' cannot be accessed/found.");
        }

        return appsettingsPath;
    }
}
