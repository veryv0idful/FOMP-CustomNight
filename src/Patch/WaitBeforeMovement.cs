using HarmonyLib;
using static CustomNight.CustomNightManager;
using Random = UnityEngine.Random;

namespace CustomNight.Patch;

[HarmonyPatch(typeof(Animatronic._WaitBeforeMoving_d__78), "MoveNext")]
public static class WaitBeforeMovingPatch
{
    static bool Prefix(Animatronic._WaitBeforeMoving_d__78 __instance, ref bool __result)
    {
        if (!IsPlayingAsHost) return true;

        Animatronic animatronic = __instance.__4__this;
        if (animatronic == null) return true;

        int state = __instance.__1__state;

        switch (state)
        {
            case 0:
            {

                if (!animatronic.IsServer)
                {
                    __instance.__1__state = -1;
                    __result = false;
                    return false;
                }

                if (!GracePeriodPassed)
                {
                    __instance.__2__current = null;
                    __result = true;
                    return false;
                }
                
                __instance.__1__state = -1;


                AnimatronicID animId = animatronic.GetId();
                AnimatronicProfile animProfile = animId.GetProfile();

                float waitTime = __instance.waitTime;

                if (NightSettings.GetAi(animId) != -1)
                {
                    waitTime = animProfile.GetCooldown(NightSettings.GetAi(animId));
                    animatronic.currentMovementWaitTime.Value = waitTime;
                }
                
                if (waitTime > 2f)
                {
                    waitTime += Random.Range(-1f, 1f);
                    __instance.waitTime = waitTime;
                }
                

                AnimatronicManager mgr = AnimatronicManager.Instance;

                __instance._foxy_5__2 = (mgr != null && animatronic == mgr.foxy) ? mgr.foxy : null;
                __instance._freddy_5__3 = animatronic.IsFreddy ? mgr?.freddy : null;

                __instance._totalWaitUnits_5__4 = waitTime;
                __instance._remaining_5__5 = waitTime;

                ComputeTimerState(__instance, out bool paused, out float ups);
                __instance._paused_5__6 = paused;
                __instance._unitsPerSecond_5__7 = ups;

                double now = animatronic.NetworkManager.ServerTime.Time;
                __instance._lastServerTime_5__8 = now;

                animatronic.PublishMoveTimer(
                    __instance._remaining_5__5,
                    __instance._totalWaitUnits_5__4,
                    __instance._paused_5__6,
                    now,
                    __instance._unitsPerSecond_5__7);

                return Continue(__instance, animatronic, ref __result);
            }
            case 1:
            {
                __instance.__1__state = -1;

                double now = animatronic.NetworkManager.ServerTime.Time;

                float elapsed = (float)(now - __instance._lastServerTime_5__8);

                if (!__instance._paused_5__6)
                    __instance._remaining_5__5 -= elapsed * __instance._unitsPerSecond_5__7;

                __instance._remaining_5__5 = Mathf.Max(0f, __instance._remaining_5__5);

                if (!(__instance._remaining_5__5 > 0f)) return Continue(__instance, animatronic, ref __result);
                
                ComputeTimerState(__instance, out bool newPaused, out float newUps);

                bool pauseChanged = newPaused != __instance._paused_5__6;
                float tol = Mathf.Max(Mathf.Abs(newUps), Mathf.Abs(__instance._unitsPerSecond_5__7)) * 1e-6f;
                tol = Mathf.Max(tol, Mathf.Epsilon * 8f);
                bool speedChanged = Mathf.Abs(__instance._unitsPerSecond_5__7 - newUps) >= tol;

                if (pauseChanged || speedChanged)
                {
                    __instance._unitsPerSecond_5__7 = newUps;
                    __instance._paused_5__6 = newPaused;

                    animatronic.PublishMoveTimer(
                        __instance._remaining_5__5,
                        __instance._totalWaitUnits_5__4,
                        newPaused,
                        now,
                        newUps);
                }

                __instance._lastServerTime_5__8 = now;

                return Continue(__instance, animatronic, ref __result);
            }
            default:
                __result = false;
                return false;
        }
    }

    private static bool Continue(Animatronic._WaitBeforeMoving_d__78 inst, Animatronic animatronic, ref bool __result)
    {
        if (inst._remaining_5__5 > 0f)
        {
            inst.__2__current = animatronic.GetId().GetAi() < 30 ? new WaitForSeconds(0.1f) : null;
            inst.__1__state = 1;
            __result = true;
            return false;
        }

        animatronic.PublishMoveTimer(
            0f,
            inst._totalWaitUnits_5__4,
            false,
            animatronic.NetworkManager.ServerTime.Time,
            1f);

        __result = false;
        return false;
    }

    private static void ComputeTimerState(Animatronic._WaitBeforeMoving_d__78 inst, out bool paused, out float unitsPerSecond)
    {
        paused = false;
        unitsPerSecond = 1f;

        if (inst._foxy_5__2 != null && inst._foxy_5__2.IsFoxyLocked())
            paused = true;

        Freddy freddy = inst._freddy_5__3;
        if (freddy == null) return;

        if (NightSettings.AlternativeFreddy)
        {
            GlobalCameraSystem cams = GlobalCameraSystem.Instance;

            if (cams != null)
            {
                if (cams.server_FreddyWind > 0f)
                    paused = true;
            }
            unitsPerSecond = 1f;
        }
        else
        {
            float slowness = Mathf.Max(0.0001f, freddy.GetSlownessFromWindTeir());
            unitsPerSecond = 1f / slowness;
        }
    }
}