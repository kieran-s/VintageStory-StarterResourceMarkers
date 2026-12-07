using System.Collections.Generic;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace StarterResourceMarkers.Data;

public readonly record struct ResourceMarkerType(
        string Title,
        string Icon,
        int Color
    );

public static class ResourceMarkers
{
    public static IReadOnlyDictionary<ResourceGroupsEnum, ResourceMarkerType> All { get; } =
        new Dictionary<ResourceGroupsEnum, ResourceMarkerType>
        {
            {
                ResourceGroupsEnum.Clay, new("Clay Nearby", "vessel", ColorUtil.Hex2Int("#D2AD7B"))
            },
            {
                ResourceGroupsEnum.ClayRed, new("Red Clay Nearby", "vessel", ColorUtil.Hex2Int("#C44E3B"))
            },
            {
                ResourceGroupsEnum.ClayBlue, new("Blue Clay Nearby", "vessel", ColorUtil.Hex2Int("#527FC4"))
            },
            {
                ResourceGroupsEnum.Peat, new("Peat Nearby", "rocks", ColorUtil.Hex2Int("#805638"))
            },
            {
                ResourceGroupsEnum.Copper, new("Copper Nearby", "rocks", ColorUtil.Hex2Int("#B87333"))
            },
            {
                ResourceGroupsEnum.Tin, new("Tin Nearby", "rocks", ColorUtil.Hex2Int("#B8C4CC"))
            }
        };
}