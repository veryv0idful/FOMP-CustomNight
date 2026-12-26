using System.Collections;
using System.Reflection;
using System.Text.Json;
using CustomNight.Util;
using UnityEngine.SceneManagement;

namespace CustomNight;

public static class CustomNightManager
{

  public static bool IsHost => MultiplayerManager.Instance && MultiplayerManager.Instance.IsHost;
  public static bool IsPlaying => GameManager.Instance && GameManager.Instance.isPlaying;
  public static bool IsPlayingAsHost => IsHost && IsPlaying;
  public static bool InLobby => SceneManager.GetActiveScene().name == "Lobby";
  
  public static bool GracePeriodPassed => GameManager.Instance.CurrentGameTime >= NightSettings.GracePeriod;
  public static CustomNightSettings NightSettings { get; private set; }
  
  private static bool _wasHost;

  public static PresetId CurrentPreset => NightSettings.Preset;

  public static bool CanEditSettings => IsHost && CurrentPreset == PresetId.Custom;




  internal static IEnumerator OnGameStart()
  {
    DebugLogs();
    if (!IsHost) yield break;
    while (!IsPlaying) yield return null;

    foreach (AnimatronicID animID in AiManager.AnimatronicIDs) animID.SetCustomAiLevel(NightSettings.GetAi(animID));

    SetNightProperties();
  }
  
  
  internal static void SceneLoaded(string name)
  {
    if (name == "Lobby")
    {
      if (!IsHost || _wasHost) return;
      NightSettings = CustomNightSettings.Load();
      _wasHost = true;
      return;
    }

    if (!_wasHost) return;

    NightSettings.Save();

    if (name == "MainMenu") _wasHost = false;
  }

  private static void SetNightProperties()
  {
    if (!IsPlayingAsHost) return;

    NightSettings.Save();
    GameManager.Instance.gameEndTime.Value = NightSettings.NightTime * 60;
    PlayerRoleManager.Instance.partsAndServiceBehaviour.generator.server_MaxChargeTime = NightSettings.MaxChargeTime;

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role is PlayerRoles.PurpleGuy or PlayerRoles.None) continue;

      PlayerBehaviour player = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      player.SetPower(NightSettings.StartingPower);
    }
    PowerUtil.SetReservePower(NightSettings.StartingReserveEnergy);

    if (NightSettings.DisableWordle)
    {
      WordleSystem.Instance.gameState.Value = WordleSystem.WordleGameState.Loss;
      PurpleGuyWordleSystem.Instance.gameState.Value = PurpleGuyWordleSystem.WordleGameState.Loss;
    }
  }
  internal static void Update()
  {
    SettingsSync.Update();
    if (!IsPlayingAsHost) return;
    
    if (NightSettings.ForceJanitorLms && PlayerRoleManager.Instance.CountPlayersAlive() > 1) PlayerRoleManager.Instance.janitorBehaviour.oxygenServer = 300;
    
    Zap endo = AnimatronicManager.Instance.zap;
    if (!endo.enabled) endo.moveSpeed = 0;
    
    if (NightSettings.InfiniteEnergy && !Mathf.Approximately(PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value, 800))
    {
      PlayerRoleManager.Instance.purpleGuyBehaviour.energy.Value = 800;
    }

    foreach (PlayerRoles role in PlayerRoleManager.Instance.participatingPlayers)
    {
      if (role == PlayerRoles.PurpleGuy || role == PlayerRoles.None) continue;
      PlayerBehaviour playerBehaviour = PlayerRoleManager.Instance.GetPlayerBehaviourFromRole(role);
      playerBehaviour.SetPower(Mathf.Min(playerBehaviour.server_currentPower, NightSettings.MaxPower));
    }
  }

  public static void ResetNightSettings()
  {
    NightSettings = new();
  }

  
  public static void SelectPreset(PresetId id)
  {
    if (CurrentPreset == PresetId.Custom) NightSettings.Save();

    NightSettings = id == PresetId.Custom ? CustomNightSettings.Load() : Presets.All[id]();
    NightSettings.Preset = id;
  }
  

  public static void NightSettingsFromJson(string json)
  {
    NightSettings = JsonSerializer.Deserialize<CustomNightSettings>(json, CustomNightSettings.SaveOptions);
  }

  private static void DebugLogs()
  {
#if MELON
    foreach ((FieldInfo field, SettingAttribute attr) in CustomNightSettings.Settings)
      MelonLogger.Msg($"Set {attr.Name} to {field.GetValue(NightSettings)}");
#endif
  }
}