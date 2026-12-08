using StarterResourceMarkers.Data;
using StarterResourceMarkers.Services;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Server;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace StarterResourceMarkers;

public class StarterResourceMarkersModSystem : ModSystem
{
    // API
    private ICoreServerAPI _vsapi = null!;
    
    // Data
    private WorldInfo _worldInfo;
    private ModConfig _config;
    
    // Services
    private ModConfigService _configService = null!;
    private RunnerService _runnerService = null!;
    private ChunkCollectorService _chunkCollectorService = null!;
    private ChunkInspectorService _chunkInspectorService = null!;
    private ResourceGoalCompilationService _resourceGoalCompilationService = null!;
    private WorldDataStoreService _worldDataStoreService = null!;
    private PlayerDataStoreService _playerDataStoreService = null!;
    private WaypointService _waypointService = null!;
    
    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        _vsapi = api;
        LoggerUtility.Initialize(api.Logger);
        
        // Config
        _configService = new ModConfigService(_vsapi);
        _config = _configService.Load();
        LoggerUtility.SetDebugMode(_config.DebugMode);
        
        // Build Services
        _worldDataStoreService = new WorldDataStoreService(_vsapi);
        _playerDataStoreService = new PlayerDataStoreService(_vsapi);
        _waypointService = new WaypointService(_vsapi, _worldDataStoreService, _playerDataStoreService);
        
        // Event Hooks
        api.Event.PlayerNowPlaying +=  OnPlayerJoin;
        api.Event.ServerRunPhase(
                EnumServerRunPhase.RunGame,
                OnRun
            );
        
        // Chat command hooks
        api.ChatCommands
            .Create("srm")
            .WithDescription("Starter Resource Markers")
            .RequiresPrivilege(Privilege.chat)
            .BeginSubCommand("status")
                .WithDescription("Check the status of the scan")
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args =>
            {
                if (_runnerService == null)
                {
                    return TextCommandResult.Error("Mod is not ready");
                }

                if (_runnerService.Running == true)
                {
                    int chunks = _runnerService.ChunksScanned;
                    int total = _runnerService.TotalChunks;
                    return TextCommandResult.Success($"Scan is still in progress, {chunks} scanned of {total}.");
                }

                var data = _worldDataStoreService.Fetch();
                if (data.Searched == true)
                {
                    return TextCommandResult.Success("Scan has finished");
                }

                return TextCommandResult.Success("Scan has not finished and is not running. Unsure what is happening.");
            })
                .EndSubCommand()
            .BeginSubCommand("waypoints")
                .WithDescription("Recreate the waypoints on your map (May result in duplicates)")
                .RequiresPrivilege(Privilege.chat)
                .RequiresPlayer()
                .HandleWith(args =>
            {
                if (_runnerService == null)
                {
                    return TextCommandResult.Error("Mod is not ready");
                }

                if (_runnerService.Running == true)
                {
                    return TextCommandResult.Error("Scan is still in progress, waypoints will be added after it finishes.");
                }
                
                if (args.Caller?.Player is not IServerPlayer player)
                {
                    return TextCommandResult.Error("Caller is not a player");
                }
                
                _playerDataStoreService.Reset(player);
                _waypointService.CreateResourceWaypoints(player, _config);
                
                return TextCommandResult.Success("Finished attempting to place waypoints.");
            })
                .EndSubCommand()
            .BeginSubCommand("rescan")
                .WithDescription("Delete stored results and rescan")
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(args =>
            {
                if (_runnerService == null)
                {
                    return TextCommandResult.Error("Mod is not ready");
                }

                if (_runnerService.Running == true)
                {
                    return TextCommandResult.Error("Scan is already running");
                }
                
                _worldDataStoreService.Reset();
                _config = _configService.Load();

                _runnerService.Run(_config);
                
                return TextCommandResult.Success("Initiating Rescan");
            })
            .EndSubCommand();
        
        // Log load confirmation
        LoggerUtility.Log("Loaded Successfully");
    }

    private void OnRun()
    {
        // Initialise data
        var spawn = _vsapi.World.DefaultSpawnPosition;
        _worldInfo = new WorldInfo(
            ChunkSize: GlobalConstants.ChunkSize,
            MapSizeX: _vsapi.WorldManager.MapSizeX,
            MapSizeY: _vsapi.WorldManager.MapSizeY,
            MapSizeZ: _vsapi.WorldManager.MapSizeZ,
            SpawnX: spawn.X,
            SpawnY: spawn.Y,
            SpawnZ: spawn.Z
            );
        
        // Build Services reliant on run-data or these services
        _chunkCollectorService = new ChunkCollectorService(_worldInfo);
        _chunkInspectorService = new ChunkInspectorService(_vsapi, _worldInfo);
        _resourceGoalCompilationService = new ResourceGoalCompilationService(_vsapi);
        _runnerService = new RunnerService(
                _vsapi,
                _chunkCollectorService, 
                _chunkInspectorService, 
                _resourceGoalCompilationService,
                _worldDataStoreService,
                _waypointService
            );
        
        // Run services
        _runnerService.Run(_config);
    }

    private void OnPlayerJoin(IServerPlayer player)
    {
        _waypointService.CreateResourceWaypoints(player, _config);
    }
    
    public override void Dispose()
    {
        if (_vsapi != null)
        {
            _vsapi.Event.PlayerNowPlaying -= OnPlayerJoin;
        }

        base.Dispose();
    }
}