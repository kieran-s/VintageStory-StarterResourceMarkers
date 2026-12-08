namespace StarterResourceMarkers.Data;

public class ModConfig
{
    // Chunks
    public int SearchRadius { get; set; } = 20;
    
    // Are we combining clay?
    public bool GroupClayTypes { get; set; } = true;
    
    // Resources to search for
    public int ResourceClay { get; set; } = 1;
    public int ResourceClayRed { get; set; } = 0;
    public int ResourceClayBlue { get; set; } = 0;
    public int ResourcePeat { get; set; } = 1;
    public int ResourceCopper { get; set; } = 2;
    public int ResourceTin { get; set; } = 0;
    
    // Misc
    public bool DebugMode { get; set; } = false;
    public bool VerboseMessages { get; set; } = true;
}