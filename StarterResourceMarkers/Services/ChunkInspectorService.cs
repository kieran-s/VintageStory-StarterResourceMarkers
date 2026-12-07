using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class ChunkInspectorService (ICoreServerAPI api, WorldInfo worldInfo)
{
    public void Peek(
            ChunkCoordinates coords,
            IReadOnlyDictionary<int, ResourceGroupsEnum> targetResources,
            Action<HashSet<ResourceGroupsEnum>> onComplete
        )
    {
        
        api.WorldManager.PeekChunkColumn(
                coords.X,
                coords.Z,
                new ChunkPeekOptions
                {
                    UntilPass = EnumWorldGenPass.TerrainFeatures,
                    OnGenerated = columns => OnGenerated(coords, columns, targetResources, onComplete)
                }
            );
    }

    private void OnGenerated(
            ChunkCoordinates requestedCoords,
            Dictionary<Vec2i, IServerChunk[]> columns,
            IReadOnlyDictionary<int, ResourceGroupsEnum> targetResources,
            Action<HashSet<ResourceGroupsEnum>> onComplete
        )
    {
        // Setup
        var locatedResources = new HashSet<ResourceGroupsEnum>();
        
        // Get the specific peeked chunk column
        var keyCoords = new Vec2i(requestedCoords.X, requestedCoords.Z);

        if (!columns.TryGetValue(keyCoords, out var chunks))
        {
            LoggerUtility.Log($"Chunk Column {requestedCoords.X}/{requestedCoords.Z} not found");
            onComplete(locatedResources);
            return;
        }
        
        // Get the heightmap for the peeked chunk
        var heightMap = chunks[0].MapChunk.WorldGenTerrainHeightMap;

        int chunkSize = worldInfo.ChunkSize;
        int worldCeiling = worldInfo.MapSizeY - 1;
        
        // Loop through the chunk
        for (int z = 0; z < chunkSize; z++)
        {
            for (int x = 0; x < chunkSize; x++)
            {
                int groundY = heightMap[(z * chunkSize) + x];
                int minY = Math.Max(0, groundY - 1);
                int maxY = Math.Min(worldCeiling, groundY + 1);

                for (int y = minY; y <= maxY; y++)
                {
                    int verticalChunkIndex = y / chunkSize;
                    int verticalBlockLocalY = y % chunkSize;

                    int blockIndex = (verticalBlockLocalY * chunkSize + z) * chunkSize + x;

                    int blockId = chunks[verticalChunkIndex].Data[blockIndex];

                    if (targetResources.TryGetValue(blockId, out var resourceGroup))
                    {
                        locatedResources.Add(resourceGroup);
                    }
                }
            }
        }
        
        onComplete(locatedResources);
    }
}