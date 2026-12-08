using System;
using System.Collections.Generic;
using System.Linq;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace StarterResourceMarkers.Services;

public class WaypointService(ICoreServerAPI api, WorldDataStoreService worldDataService, PlayerDataStoreService playerDataService)
{
    public bool CreateWaypoint(
        IServerPlayer player,
        Vec3d position,
        string title,
        string icon,
        int color,
        bool pinned = false
    )
    {
        var waypointLayer = api.ModLoader
            .GetModSystem<WorldMapManager>()?
            .MapLayers
            .OfType<WaypointMapLayer>()
            .FirstOrDefault();

        if (waypointLayer == null)
        {
            LoggerUtility.Log($"Unable to allocate {player.PlayerName} a waypoint - no layer");
            return false;
        }
        
        if (!waypointLayer.WaypointIcons.ContainsKey(icon))
        {
            icon = "circle";
        }
        
        var waypoint = new Waypoint
        {
            Position = new Vec3d(position.X, position.Y, position.Z),
            Title = title,
            Icon = icon,
            Color = color | (255 << 24),
            Pinned = pinned,
            OwningPlayerUid = player.PlayerUID,
            Guid = Guid.NewGuid().ToString()
        };

        waypointLayer.AddWaypoint(waypoint, player);
        
        return true;
    }

    public void CreateResourceWaypoints(IServerPlayer player, ModConfig config)
    {
        var worldData = worldDataService.Fetch();
        var playerData = playerDataService.Fetch(player);

        if (worldData.Searched == false) return;
        if (playerData.WaypointsPlaced == true) return;

        var defaults = ResourceMarkers.All;

        int placed = 0;
        bool failed = false;
        
        // What we should be searching for
        var requestedItems = new Dictionary<ResourceGroupsEnum, int>
        {
            { ResourceGroupsEnum.Clay, config.ResourceClay},
            { ResourceGroupsEnum.ClayRed, config.ResourceClayRed},
            { ResourceGroupsEnum.ClayBlue, config.ResourceClayBlue},
            { ResourceGroupsEnum.Peat, config.ResourcePeat},
            { ResourceGroupsEnum.Copper, config.ResourceCopper},
            { ResourceGroupsEnum.Tin, config.ResourceTin}
        };
        requestedItems = requestedItems.Where(i => i.Value > 0).ToDictionary();
        if (config.GroupClayTypes)
        {
            requestedItems.Remove(ResourceGroupsEnum.ClayBlue);
            requestedItems.Remove(ResourceGroupsEnum.ClayRed);
        }
        else
        {
            requestedItems.Remove(ResourceGroupsEnum.Clay);
        }
        
        // What was found
        var foundItems = worldData.Resources;

        // Our output
        var messageComponents = new List<string>();
        var notFoundItems = new List<string>();
        
        foreach (var req in requestedItems)
        {
            if (!foundItems.TryGetValue(req.Key, out var locations))
            {
                notFoundItems.Add($"{req.Key}");
                continue;
            }

            int found = locations.Count;
            messageComponents.Add($"{found}/{req.Value} {req.Key}");
        }

        var message = "Located: ";
        if (messageComponents.Count > 0)
        {
            message += string.Join(", ", messageComponents) + ".";
        }

        if (notFoundItems.Count > 0)
        {
            message += " Not found near spawn: " + string.Join(", ", notFoundItems) + ".";
        }
        
        // Place the markers
        foreach (var (resource, locations) in worldData.Resources)
        {
            if (!defaults.TryGetValue(resource, out var markerDetails))
            {
                LoggerUtility.Warn($"No Marker values for {resource}");
                continue;
            }
            
            foreach (var coords in locations)
            {
                var pos = ChunkUtilities.GetChunkCentreCoordinates(coords, GlobalConstants.ChunkSize);
                var pos3D = new Vec3d(
                    pos.X,
                    0,
                    pos.Z
                );

                var status = CreateWaypoint(
                    player,
                    pos3D,
                    markerDetails.Title,
                    markerDetails.Icon,
                    markerDetails.Color
                );
                if (status)
                {
                    placed++;
                }
            }
        }

        if (!failed)
        {
            playerDataService.Store(player, new PlayerDataStore
            {
                WaypointsPlaced = true
            });
        
            player.SendMessage(
                GlobalConstants.GeneralChatGroup,
                $"Starting Resources: {placed} markers placed. {message}",
                EnumChatType.Notification
            );
        }
        else
        {
            player.SendMessage(
                GlobalConstants.GeneralChatGroup,
                $"Unable to place waypoints. Use /SRM WAYPOINTS to retry.",
                EnumChatType.Notification
            );
        }
    }

    public void CreateForAllOnlinePlayers(ModConfig config)
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            CreateResourceWaypoints(player, config);
        }
    }
}