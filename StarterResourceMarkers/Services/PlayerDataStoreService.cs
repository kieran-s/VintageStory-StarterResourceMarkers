using System.Text;
using Newtonsoft.Json;
using StarterResourceMarkers.Data;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class PlayerDataStoreService (ICoreServerAPI api)
{
    private const string DataKey = "starterresourcemarkers:playerdata";
    
    public PlayerDataStore Fetch(IServerPlayer player)
    {
        var data = player.GetModdata(DataKey);

        if (data == null) return new PlayerDataStore();
        
        var json = Encoding.UTF8.GetString(data);
        
        return JsonConvert.DeserializeObject<PlayerDataStore>(json) ?? new PlayerDataStore();
    }

    public void Store(
            IServerPlayer player,
            PlayerDataStore playerDataStore
        )
    {
        var json = JsonConvert.SerializeObject(playerDataStore);
        
        player.SetModdata(DataKey, Encoding.UTF8.GetBytes(json));
    }

    public void Reset(IServerPlayer player)
    {
        Store(player, new PlayerDataStore());
    }
}