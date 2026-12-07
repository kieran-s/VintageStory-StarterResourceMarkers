using System.Collections.Generic;
using System.Linq;
using StarterResourceMarkers.Data;
using StarterResourceMarkers.Utilities;

namespace StarterResourceMarkers.Services;

public class ChunkCollectorService(WorldInfo worldInfo)
{
    /// <summary>
    /// Generates a list of suitable chunks for searching ordered by distance from spawn
    /// </summary>
    /// <param name="radius">Distance in chunks</param>
    /// <returns>List of searchable chunks (may or may not be loaded)</returns>
    public Queue<ChunkCoordinates> GenerateList(int radius)
    {
        var spawn = worldInfo.SpawnChunk;
        long squaredRadius = (long)radius * radius;

        var validChunks = new List<(
                ChunkCoordinates Coordinates,
                long SquaredDistance
            )>();

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                // We want the actual coordinates based on the offset from spawn
                var chunk =  new ChunkCoordinates(
                        spawn.X + x, 
                        spawn.Z + z
                    );
                
                // Ignore/skip if out of bounds
                if (!ChunkUtilities.IsChunkWithinBounds(chunk, worldInfo)) continue;

                // Get the distance from spawn
                long squaredDistance = ChunkUtilities.SquaredDistanceBetweenChunks(spawn, chunk);

                // Remove corners to make it circular
                if (squaredDistance > squaredRadius) continue;
                
                // Add to our usable chunks list
                validChunks.Add((chunk, squaredDistance));
            }
        }

        return new Queue<ChunkCoordinates>(
                validChunks
                    .OrderBy(c => c.SquaredDistance)
                    .Select(c => c.Coordinates)
            );
    }
}