using System.Collections.Generic;

namespace StarterResourceMarkers.Data;

public class WorldDataStore
{
    public bool Searched { get; set; }
    
    public Dictionary<ResourceGroupsEnum, List<ChunkCoordinates>> Resources { get; set; }
}