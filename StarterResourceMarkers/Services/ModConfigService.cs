using System;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class ModConfigService (ICoreServerAPI api)
{
    private const string ConfigFile = "starter-resource-marker.json";

    public ModConfig Load()
    {
        try
        {
            var config = api.LoadModConfig<ModConfig>(ConfigFile);

            if (config == null)
            {
                config = new ModConfig();
                Save(config);
            }

            var validatedConfig = Validate(config);
            CheckWarn(validatedConfig);
            return validatedConfig;
        }
        catch (Exception e)
        {
            LoggerUtility.Error($"Error loading mod config: {e.Message}");
            return new ModConfig();
        }
    }

    public void Save(ModConfig config)
    {
        api.StoreModConfig(config, ConfigFile);
    }

    public ModConfig Validate(ModConfig config)
    {
        var defaultSettings = new ModConfig();
        
        // Search Radius
        if (config.SearchRadius < 1)
        {
            config.SearchRadius = defaultSettings.SearchRadius;
        }
        
        // Resource Quantities
        if (config.ResourceClay < 0)
        {
            config.ResourceClay = defaultSettings.ResourceClay;
        }

        if (config.ResourceClayBlue < 0)
        {
            config.ResourceClayBlue = defaultSettings.ResourceClayBlue;
        }

        if (config.ResourceClayRed < 0)
        {
            config.ResourceClayRed = defaultSettings.ResourceClayRed;
        }

        if (config.ResourcePeat < 0)
        {
            config.ResourcePeat = defaultSettings.ResourcePeat;
        }

        if (config.ResourceCopper < 0)
        {
            config.ResourceCopper = defaultSettings.ResourceCopper;
        }

        if (config.ResourceTin < 0)
        {
            config.ResourceTin = defaultSettings.ResourceTin;
        }

        return config;
    }

    public void CheckWarn(ModConfig config)
    {
        if (config.SearchRadius > 30)
        {
            LoggerUtility.Warn($"Radius is set to {config.SearchRadius} - this may take a long time");
        }

        int clayMarkers = config.GroupClayTypes ? config.ResourceClay : (config.ResourceClayBlue + config.ResourceClayRed);
        int totalMarkers = config.ResourceCopper + config.ResourceTin + config.ResourcePeat + clayMarkers;

        if (totalMarkers < 1)
        {
            LoggerUtility.Warn($"No resources are set to be marked.");
        }
    }
}