using System;
using System.Collections.Generic;
using System.Linq;
using StarterResourceMarkers.Data;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class ResourceGoalCompilationService (ICoreServerAPI api)
{
    public Dictionary<int, ResourceGroupsEnum> RequestedBlockIds(
        IEnumerable<ResourceGroupsEnum> requestedGroups
    )
    {
        var groups = requestedGroups.ToHashSet();

        var codes = ResourceNames.All
            .Where(resource => groups.Contains(resource.ResourceGroup))
            .ToList();

        var output = new Dictionary<int, ResourceGroupsEnum>();

        foreach (var block in api.World.Blocks)
        {
            if (block?.Code == null) continue;

            foreach (var resource in codes)
            {
                bool match = false;
                if (resource.ExactCodeMatch)
                {
                    match = block.Code.Path.Equals(resource.BlockCode, StringComparison.Ordinal);
                }
                else
                {
                    match = block.Code.Path.StartsWith(resource.BlockCode, StringComparison.Ordinal);
                }

                if (!match) continue;
                
                output.TryAdd(block.Id, resource.ResourceGroup);
                break;
            }
        }

        return output;
    }
}