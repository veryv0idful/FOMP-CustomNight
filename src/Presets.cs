using System.Collections.Generic;
namespace CustomNight;

public enum PresetId { Custom, Night7plus,DontForgetWindFreddy,WordleHell }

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
            MaxChargeTime = 12
        },
        [PresetId.DontForgetWindFreddy] = () => new()
        {
            [AnimatronicID.Bonnie] = 40,
            [AnimatronicID.Chica] = 40,
            [AnimatronicID.Freddy] = 100,
            [AnimatronicID.Foxy] = 40,
            [AnimatronicID.Golden] = 40,
            [AnimatronicID.Zap] = 20,
            [AnimatronicID.Keypad] = 30,
            [AnimatronicID.Maintenance] = 30,

            AlternativeFreddy = true,
            UnWindRate = 0.3f,
            WindRate = 0.4f,
            MaxChargeTime = 7,
            FreddyMoveResetWind = 0f,
        },
        [PresetId.WordleHell] = () => new()
        {
            [AnimatronicID.Bonnie] = 100,
            [AnimatronicID.Chica] = 100,
            [AnimatronicID.Freddy] = 100,
            [AnimatronicID.Foxy] = 100,
            [AnimatronicID.Golden] = 100,
            [AnimatronicID.Zap] = 100,
            [AnimatronicID.Keypad] = 100,
            [AnimatronicID.Maintenance] = 100,

            WindRate = 0f,
            FreddyMoveResetWind = 0f,
            GracePeriod = 8,
            NightTime = 1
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