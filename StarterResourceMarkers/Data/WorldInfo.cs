using StarterResourceMarkers.Utilities;

namespace StarterResourceMarkers.Data;

public readonly record struct WorldInfo(
    int ChunkSize,
    int MapSizeX,
    int MapSizeY,
    int MapSizeZ,
    double SpawnX,
    double SpawnY,
    double SpawnZ
)
{
    // Max Chunk id per axis
    public int MaxChunkX => (MapSizeX - 1) / ChunkSize;
    public int MaxChunkY => (MapSizeY - 1) / ChunkSize;
    public int MaxChunkZ => (MapSizeZ - 1) / ChunkSize;

    // Max chunk count per axis
    public int ChunkCountX => MaxChunkX + 1;
    public int ChunkCountY => MaxChunkY + 1;
    public int ChunkCountZ => MaxChunkZ + 1;
    
    // World Spawn
    public ChunkCoordinates SpawnChunk =>
        ChunkUtilities.BlockCoordinatesToChunk(
            ChunkSize, SpawnX, SpawnZ
        );

    public int SpawnChunkX => SpawnChunk.X;
    public int SpawnChunkZ => SpawnChunk.Z;
};