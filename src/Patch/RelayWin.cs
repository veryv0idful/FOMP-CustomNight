using HarmonyLib;

namespace CustomNight.Patch;

[HarmonyPatch(typeof(GameManager),nameof(GameManager.RelayGameWinClientRpc))]
public class RelayWin
{
    static void Prefix(GameManager __instance)
    {
        if (__instance.__rpc_exec_stage == NetworkBehaviour.__RpcExecStage.Client && (__instance.IsHost || SettingsSync.HasHostSettings))
            Presets.AddWin(CustomNightManager.CurrentPreset);
    }
}