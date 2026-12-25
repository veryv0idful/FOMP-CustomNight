using System.Text.Json;
using Unity.Collections;

namespace CustomNight;

public static class SettingsSync
{
    private const string Message = "CustomNight.Settings";
    private static string _last;
    private static string _lastSent;
    private static int _lastClientCount;

    private static bool _registered;
    
    public static bool HasHostSettings => _last != null;
    
    private static float _nextSync;

    public static void Update()
    {
        EnsureRegistered();

        if (!CustomNightManager.IsHost || !CustomNightManager.InLobby || Time.unscaledTime < _nextSync) return;

        _nextSync = Time.unscaledTime + 1f;
        SendIfChanged();
    }
    

    public static void EnsureRegistered()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null || !networkManager.IsListening)
        {
            _registered = false;
            _lastSent = null;
            _last = null;
            return;
        }

        if (_registered || networkManager.CustomMessagingManager == null) return;

        _last = null;
        networkManager.CustomMessagingManager.RegisterNamedMessageHandler(
            Message, new Action<ulong, FastBufferReader>(Receive));
        _registered = true;
    }

    
    
    public static void SendIfChanged()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null || !networkManager.IsListening || networkManager.CustomMessagingManager == null) return;

        string json = JsonSerializer.Serialize(CustomNightManager.NightSettings, CustomNightSettings.SaveOptions);
        
        int clientCount = MultiplayerManager.Instance.playerDataList.Count;
        if (clientCount < 2)
        {
            _lastClientCount = clientCount;
            return;
        }
        
        if ((json == _lastSent && clientCount == _lastClientCount)) return;

        FastBufferWriter writer = new(json.Length * 2 + 16, Allocator.Temp);
        try
        {
            writer.WriteValueSafe(json);
            networkManager.CustomMessagingManager.SendNamedMessageToAll(
                Message, writer, NetworkDelivery.ReliableFragmentedSequenced);

            _lastSent = json;
            _lastClientCount = clientCount;
        }
        finally { writer.Dispose(); }
        #if MELON
            Melon<CustomNightCore>.Logger.Msg("SENT");
        #endif
    }

    private static void Receive(ulong sender, FastBufferReader reader)
    {
        if (NetworkManager.Singleton.IsHost || sender != NetworkManager.ServerClientId) return;

        reader.ReadValueSafe(out string json);
        if (json == _last) return;
        _last = json;

        CustomNightManager.NightSettingsFromJson(json);
        CustomNightPanel.Instance.RefreshContent();
    }
}