using System.Collections.Generic;

namespace StarterResourceMarkers.Data;

public static class ResourceNames
{
    public static IReadOnlyCollection<Resource> All { get; } = [
        // Clay
        new("rawclay-red-", ResourceGroupsEnum.ClayRed),
        new("rawclay-blue-", ResourceGroupsEnum.ClayBlue),
        new("rawclay-red-", ResourceGroupsEnum.Clay),
        new("rawclay-blue-", ResourceGroupsEnum.Clay),
        // Peat
        new("peat-", ResourceGroupsEnum.Peat),
        // Ores
        new("looseores-nativecopper-", ResourceGroupsEnum.Copper),
        new("looseores-cassiterite-", ResourceGroupsEnum.Tin)
    ];
}