
using HarmonyLib;

namespace CustomNight.Patch;

using static CustomNightManager; 

[HarmonyPatch(typeof(PlayerBehaviour), nameof(PlayerBehaviour.ManagePowerDrainage))]
public static class ManagePowerDrainagePatch
{
    private static bool Prefix(PlayerBehaviour __instance)
    {
        if (!__instance.IsServer) return true;

        bool isPoweredOn = __instance.isPlayerPoweredOn?.Value ?? false;
        bool isAlive = __instance.isPlayerAlive?.Value ?? false;
        if (!isPoweredOn || !isAlive) return false;

        __instance.UpdatePowerUsage();

        float usageRate = __instance.currentPowerUsage?.Value ?? 1f;
        float power = __instance.server_currentPower - usageRate * Time.deltaTime * 0.14285715f;
        power = Mathf.Clamp(power, 0f, NightSettings.MaxPower);
        __instance.server_currentPower = power;

        if (power <= 0f)
        {
            __instance.isPlayerPoweredOn.Value = false;
            __instance.server_currentPower = 0f;

            GameManager.Instance.OnPlayerPowerDownServerRpc(__instance.playerRole);
            PurpleGuy.Instance.OnPlayerPowerDownServerRpc(__instance.playerRole);
        }

        return false;
    }
}

[HarmonyPatch(typeof(PlayerBehaviour), nameof(PlayerBehaviour.HandlePlayerUpdate))]
public static class HandlePlayerUpdateByteSyncPatch
{
    private static void Postfix(PlayerBehaviour __instance)
    {
        if (!__instance.IsServer) return;
        if (__instance.currentPowerByte == null) return;

        float maxPower = NightSettings.MaxPower;
        float normalized = maxPower > 0f ? Mathf.Clamp01(__instance.server_currentPower / maxPower) : 0f;
        byte quantizedByte = (byte)Mathf.RoundToInt(normalized * 255f);

        if (__instance.currentPowerByte.Value != quantizedByte)
        {
            __instance.currentPowerByte.Value = quantizedByte;
        }
    }
}


[HarmonyPatch(typeof(PlayerBehaviour), nameof(PlayerBehaviour.Server_RemovePower))]
public static class RemovePowerPatch
{
    private static bool Prefix(PlayerBehaviour __instance, float value)
    {
        if (__instance.server_currentPower > NightSettings.MaxPower)
            __instance.server_currentPower = NightSettings.MaxPower;
        __instance.server_currentPower -= value;
        
        return false;
    }
}

[HarmonyPatch(typeof(PlayerBehaviour), nameof(PlayerBehaviour.Server_FoxyDrainPower))]
public static class FoxyRemovePowerPatch
{
    private static bool Prefix(PlayerBehaviour __instance, float drainAmount)
    {

        if (__instance.playerRole == PlayerRoles.Janitor) return false;
        
        if (__instance.server_currentPower > NightSettings.MaxPower)
            __instance.server_currentPower = NightSettings.MaxPower;
        __instance.server_currentPower -= drainAmount;
        
        return false;
    }
}