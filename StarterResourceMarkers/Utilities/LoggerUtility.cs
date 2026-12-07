using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Utilities;

public static class LoggerUtility
{
    private const string Prefix = "StarterResourceMarkers";
    private static ILogger _logger = null!;

    public static void Initialize(ILogger logger)
    {
        _logger = logger;
    }
    
    public static void Log(string message)
    {
        _logger.Notification($"{Prefix}: {message}");
    }

    public static void Error(string message)
    {
        _logger.Error($"{Prefix}: {message}");
    }
}