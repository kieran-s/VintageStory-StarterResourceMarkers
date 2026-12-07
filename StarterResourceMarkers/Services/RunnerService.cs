using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class RunnerService (ICoreServerAPI api)
{
    public bool Running = false;
    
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

            var coords = chunkList.Dequeue();
            
            inspectorService.Peek(coords, targetResources, returnedItems =>
            {
                
                api.Event.EnqueueMainThreadTask(() =>
                    {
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
                            
                            LoggerUtility.Log($"Found {item} in chunk {coords.X}/{coords.Z}. {requestedItemsRemaining[item]} left.");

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
                        
                        PeekNextChunk();
                    },
                        "SRM-Search"
                    );
            });
        }

        PeekNextChunk();
    }
}