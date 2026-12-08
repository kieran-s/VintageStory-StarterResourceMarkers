using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class RunnerService (
        ICoreServerAPI api,
        ChunkCollectorService collectorService,
        ChunkInspectorService inspectorService,
        ResourceGoalCompilationService resourceGoalCompilationService,
        WorldDataStoreService worldDataStoreService,
        WaypointService waypointService
    )
{
    public bool Running = false;
    public int ChunksScanned = 0;
    public int TotalChunks = 0;
    
    public void Run(ModConfig config)
    {
        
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
            { ResourceGroupsEnum.Clay, config.ResourceClay},
            { ResourceGroupsEnum.ClayRed, config.ResourceClayRed},
            { ResourceGroupsEnum.ClayBlue, config.ResourceClayBlue},
            { ResourceGroupsEnum.Peat, config.ResourcePeat},
            { ResourceGroupsEnum.Copper, config.ResourceCopper},
            { ResourceGroupsEnum.Tin, config.ResourceTin}
        };
        requestedItemsRemaining = requestedItemsRemaining.Where(i => i.Value > 0).ToDictionary();
        if (config.GroupClayTypes)
        {
            requestedItemsRemaining.Remove(ResourceGroupsEnum.ClayBlue);
            requestedItemsRemaining.Remove(ResourceGroupsEnum.ClayRed);
        }
        else
        {
            requestedItemsRemaining.Remove(ResourceGroupsEnum.Clay);
        }

        if (requestedItemsRemaining.Count == 0)
        {
            LoggerUtility.Warn("No items compiled for searching.");
            api.SendMessageToGroup(
                GlobalConstants.GeneralChatGroup,
                $"Starter Resource Markers: No items have been configured for searching. No markers will be placed.",
                EnumChatType.Notification
            );
            return;
        }
        
        LoggerUtility.Debug(
            $"Queued for Searching: {
                string.Join(
                    ", ", 
                    requestedItemsRemaining.Select(i => $"{i.Key}: {i.Value}")
                    )
            }");
        
        // Prepare variables
        var foundItems = new Dictionary<ResourceGroupsEnum, List<ChunkCoordinates>>();
        var targetResources = resourceGoalCompilationService.RequestedBlockIds(requestedItemsRemaining.Keys);
        
        // Generate list of chunks to search
        var chunkList = collectorService.GenerateList(config.SearchRadius);

        ChunksScanned = 0;
        TotalChunks = chunkList.Count;
        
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
                LoggerUtility.Debug($"Found: {JsonConvert.SerializeObject(foundItems).Replace('{','[').Replace('}',']')}");
                worldDataStoreService.Store(
                        new WorldDataStore
                        {
                            Searched = true,
                            Resources = foundItems
                        }
                    );
                waypointService.CreateForAllOnlinePlayers(config);
                return;
            }

            var nextCoords = chunkList.Dequeue();
            
            LoggerUtility.Debug($"Scanning Chunk {nextCoords.X}/{nextCoords.Z}");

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
                            
                            LoggerUtility.Debug("Scan Complete on Chunk");
                            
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

                                    LoggerUtility.Log($"Found all requested {item}");
                                }
                            }

                            ChunksScanned++;

                            if (ChunksScanned % 100 == 0 && config.VerboseMessages)
                            {
                                api.SendMessageToGroup(
                                    GlobalConstants.GeneralChatGroup,
                                    $"SRM: Scanned {ChunksScanned} chunks... {TotalChunks - ChunksScanned} to go...",
                                    EnumChatType.Notification
                                );
                            }
                            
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