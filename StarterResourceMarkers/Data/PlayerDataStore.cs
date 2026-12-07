using System.Collections.Generic;

namespace StarterResourceMarkers.Data;

public class PlayerDataStore
{
    public bool WaypointsPlaced { get; set; }
    
    // NOTE: If adding anything else here, need to tweak the chat command for re-adding waypoints
    // as it just wipes the data store to re-add waypoints
}