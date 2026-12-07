using System;
using StarterResourceMarkers.Data;

namespace StarterResourceMarkers.Utilities;

public static class ChunkUtilities
{
    public static ChunkCoordinates BlockCoordinatesToChunk(
        int chunkSize,
        double coordX,
        double coordZ
        )
    {
        return new ChunkCoordinates(
                (int)Math.Floor(coordX / chunkSize),
                (int)Math.Floor(coordZ / chunkSize)
            );
    }

    public static (int X, int Z) GetChunkCentreCoordinates(
            ChunkCoordinates chunkCoordinates,
            int chunkSize
        )
    {
        return (
                (chunkCoordinates.X * chunkSize) + (chunkSize / 2),
                (chunkCoordinates.Z * chunkSize) + (chunkSize / 2)
            );
    }

    public static long SquaredDistanceBetweenChunks(
            ChunkCoordinates chunkOne,
            ChunkCoordinates chunkTwo
        )
    {
        long dx = (long)chunkOne.X - chunkTwo.X;
        long dz = (long)chunkOne.Z - chunkTwo.Z;

        return (dx * dx) + (dz * dz);
    }

    public static bool IsChunkWithinBounds(
            ChunkCoordinates chunkCoordinates,
            WorldInfo worldInfo
        )
    {
        return chunkCoordinates.X >= 0 &&
               chunkCoordinates.Z >= 0 &&
               chunkCoordinates.X <= worldInfo.MaxChunkX &&
               chunkCoordinates.Z <= worldInfo.MaxChunkZ;
    }
}