using System.Collections.Generic;
namespace CustomNight;

public enum PresetId { Custom, Night7plus }

public static class Presets
{
    public static readonly Dictionary<PresetId, Func<CustomNightSettings>> All = new()
    {
        [PresetId.Night7plus] = () => new()
        {
            [AnimatronicID.Bonnie] = 20,
            [AnimatronicID.Chica] = 20,
            [AnimatronicID.Freddy] = 20,
            [AnimatronicID.Foxy] = 20,
            [AnimatronicID.Golden] = 20,
            [AnimatronicID.Zap] = 20,
            [AnimatronicID.Keypad] = 20,
            [AnimatronicID.Maintenance] = 20,

            NightTime = 7,
            DisableWordle = true,
            AlternativeFreddy = true,
            MaxChargeTime = 12
        },
    };

    public static bool WasBeaten(PresetId id)
    {
        return SecurePlayerPrefs.GetInt($"CN{id}Wins") > 0;
    }
    
    public static void AddWin(PresetId id)
    {
        if (id == PresetId.Custom) return;
        SecurePlayerPrefs.SetInt($"CN{id}Wins",SecurePlayerPrefs.GetInt($"CN{id}Wins")+1);
    }
}