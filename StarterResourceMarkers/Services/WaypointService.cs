using System;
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

    public void CreateResourceWaypoints(IServerPlayer player)
    {
        var worldData = worldDataService.Fetch();
        var playerData = playerDataService.Fetch(player);

        if (worldData.Searched == false) return;
        if (playerData.WaypointsPlaced == true) return;

        var defaults = ResourceMarkers.All;

        int placed = 0;

        foreach (var (resource, locations) in worldData.Resources)
        {
            if (!defaults.TryGetValue(resource, out var markerDetails))
            {
                LoggerUtility.Log($"No Marker values for {resource}");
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

                CreateWaypoint(
                    player,
                    pos3D,
                    markerDetails.Title,
                    markerDetails.Icon,
                    markerDetails.Color
                );
                placed++;
            }
        }
        
        playerDataService.Store(player, new PlayerDataStore
        {
            WaypointsPlaced = true
        });
        
        player.SendMessage(
                GlobalConstants.GeneralChatGroup,
                $"Starting Resources: {placed} waypoints placed.",
                EnumChatType.Notification
            );
    }

    public void CreateForAllOnlinePlayers()
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            CreateResourceWaypoints(player);
        }
    }
}