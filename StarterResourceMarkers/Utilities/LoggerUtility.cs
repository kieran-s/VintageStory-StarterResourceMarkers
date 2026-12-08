using System.Diagnostics;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Utilities;

public static class LoggerUtility
{
    private const string Prefix = "StarterResourceMarkers";
    private static ILogger _logger = null!;
    private static bool _debugMode = false;

    public static void Initialize(ILogger logger)
    {
        _logger = logger;
    }

    public static void SetDebugMode(bool debugMode)
    {
        _debugMode = debugMode;
    }
    
    public static void Log(string message)
    {
        _logger.Notification($"{Prefix}: {message}");
    }

    public static void Warn(string message)
    {
        _logger.Warning($"{Prefix}: {message}");
    }

    public static void Error(string message)
    {
        _logger.Error($"{Prefix}: {message}");
    }

    public static void Debug(string message)
    {
        if (_debugMode)
        {
            _logger.Debug($"{Prefix}: DEBUG: {message}");
        }
    }
}