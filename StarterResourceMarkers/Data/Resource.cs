namespace StarterResourceMarkers.Data;

public readonly record struct Resource(
        string BlockCode,
        ResourceGroupsEnum ResourceGroup,
        bool ExactCodeMatch = false
    );