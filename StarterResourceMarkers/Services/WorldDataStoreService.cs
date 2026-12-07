using System.Text;
using Newtonsoft.Json;
using StarterResourceMarkers.Data;
using Vintagestory.API.Server;

namespace StarterResourceMarkers.Services;

public class WorldDataStoreService (ICoreServerAPI api)
{
    private const string DataKey = "starterresourcemarkers:worlddata";
    
    public WorldDataStore Fetch()
    {
        var data = api.WorldManager.SaveGame.GetData(DataKey);

        if (data == null) return new WorldDataStore();

        var json = Encoding.UTF8.GetString(data);
        
        return JsonConvert.DeserializeObject<WorldDataStore>(json) ?? new WorldDataStore();
    }

    public void Store(
            WorldDataStore worldDataStore
        )
    {
        var json = JsonConvert.SerializeObject(worldDataStore);
        
        api.WorldManager.SaveGame.StoreData(DataKey, Encoding.UTF8.GetBytes(json));
    }

    public void Reset()
    {
        Store(new WorldDataStore());
    }
}