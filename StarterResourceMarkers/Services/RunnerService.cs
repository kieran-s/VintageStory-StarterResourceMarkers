using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class RunnerService (ICoreServerAPI api)
{
    public bool Running = false;
    public int ChunksScanned = 0;
    
    public void Run(
            ChunkCollectorService collectorService,
            ChunkInspectorService inspectorService,
            ResourceGoalCompilationService resourceGoalCompilationService,
            WorldDataStoreService worldDataStoreService,
            WaypointService waypointService
        )
    {
        // Load User Config
        
        // Load Stored Data
        var worldDataStore = worldDataStoreService.Fetch();
        
        // Back out if search complete
        if (worldDataStore.Searched)
        {
            LoggerUtility.Log($"Search Already Completed. {worldDataStore.Resources.Count} items stored. Cancelling.");
            return;
        }
        
        // Build Search Goals Dict
        var requestedItemsRemaining = new Dictionary<ResourceGroupsEnum, int>
        {
            // Hardcoded for now, later will be based on user config
            { ResourceGroupsEnum.Clay, 1},
            { ResourceGroupsEnum.Copper, 2 }
        };
        
        // Prepare variables
        var foundItems = new Dictionary<ResourceGroupsEnum, List<ChunkCoordinates>>();
        var targetResources = resourceGoalCompilationService.RequestedBlockIds(requestedItemsRemaining.Keys);
        
        // Generate list of chunks to search
        var chunkList = collectorService.GenerateList(20);
        
        LoggerUtility.Log($"{chunkList.Count} Chunks collected for searching");
        LoggerUtility.Log($"{targetResources.Count} Target resources");
        LoggerUtility.Log("Searching...");
        Running = true;

        // Callback-based "loop" for searching each chunk
        void PeekNextChunk()
        {
            if (chunkList.Count == 0 || requestedItemsRemaining.Count == 0)
            {
                Running = false;
                LoggerUtility.Log("Search Complete");
                LoggerUtility.Log($"Found: {JsonConvert.SerializeObject(foundItems).Replace('{','[').Replace('}',']')}");
                worldDataStoreService.Store(
                        new WorldDataStore
                        {
                            Searched = true,
                            Resources = foundItems
                        }
                    );
                waypointService.CreateForAllOnlinePlayers();
                return;
            }

            var nextCoords = chunkList.Dequeue();

            void DoPeek(ChunkCoordinates coords, int tries = 0)
            {
                bool pending = true;
                
                // Delay timeout check
                long timeoutId = api.Event.RegisterCallback(_ =>
                {
                    if (!pending) return;
                    pending = false;

                    LoggerUtility.Error($"Took 30 seconds on a chunk, possible hitch/error. Chunk {coords.X}/{coords.Z}");
                    
                    if (tries < 2)
                    {
                        tries++;
                        LoggerUtility.Log($"Retrying stalled chunk... Attempt #{tries+1}");
                        DoPeek(coords, tries);
                    }
                    else
                    {
                        api.SendMessageToGroup(
                            GlobalConstants.GeneralChatGroup,
                            $"Starter Resource Markers: Chunk scan stalled and was unable to be restarted. Use /SRM RESCAN to restart manually or reload the server.",
                            EnumChatType.Notification
                        );
                        Running = false;
                    }
                }, 30000);
                
                // Run the peek
                inspectorService.Peek(coords, targetResources, returnedItems =>
                {
                    
                    api.Event.EnqueueMainThreadTask(() =>
                        {
                            if (!pending) return;
                            pending = false;
                            api.Event.UnregisterCallback(timeoutId);
                            
                            foreach (var item in returnedItems)
                            {
                                if (!requestedItemsRemaining.ContainsKey(item)) continue;

                                if (!foundItems.TryGetValue(item, out var coordinateList))
                                {
                                    coordinateList = new List<ChunkCoordinates>();
                                    foundItems.Add(item, coordinateList);
                                }
                                
                                coordinateList.Add(coords);

                                requestedItemsRemaining[item]--;
                                
                                LoggerUtility.Log($"Found {item} in chunk {coords.X}/{coords.Z}. {requestedItemsRemaining[item]} of {item} left.");

                                if (requestedItemsRemaining[item] <= 0)
                                {
                                    requestedItemsRemaining.Remove(item);

                                    var finishedItems = targetResources
                                        .Where(entry => entry.Value == item)
                                        .Select(entry => entry.Key)
                                        .ToList();

                                    foreach (var id in finishedItems)
                                    {
                                        targetResources.Remove(id);
                                    }

                                    LoggerUtility.Log($"Finished searching for {item}");
                                }
                            }

                            ChunksScanned++;
                            PeekNextChunk();
                        },
                            "SRM-Search"
                        );
                });
            }
            DoPeek(nextCoords);
        }

        PeekNextChunk();
    }
}