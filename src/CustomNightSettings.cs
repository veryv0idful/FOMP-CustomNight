using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace CustomNight;



public sealed partial class CustomNightSettings{
    
    public int[] SelectedAiLevels = [.. Enumerable.Repeat(-1, AiManager.AnimatronicIDs.Length)];

    public PresetId Preset = PresetId.Custom;

    [Setting(Panel.General, "Night minutes", 1, 360)]
    public float NightTime = 6;
    
    [Setting(Panel.General, "Starting power", 0, 10000, 5)]
    public float StartingPower = 100;

    [Setting(Panel.General, "Max power", 0, 10000, 5)]
    public float MaxPower = 125;

    [Setting(Panel.General, "Starting generator reserve", 0, 10000, 5)]
    public float StartingReserveEnergy;
    
    [Setting(Panel.General, "Max generator charge time",0,100)]
    public float MaxChargeTime = 23f;
    
    [Setting(Panel.General, "Disable wordle")]
    public bool DisableWordle;
    
    [Setting(Panel.General, "Infinite purple guy energy")]
    public bool InfiniteEnergy;

    [Setting(Panel.General, "Force janitor last man standing")]
    public bool ForceJanitorLms;

    [Setting(Panel.Animatronic, "Minimum start movement time", 1, 30)]
    public float GracePeriod = 5;
    
    [Setting(Panel.Animatronic, "Freddy wind rate", 0, 10,0.01f)]
    public float WindRate = 0.2f;
    
    [Setting(Panel.Animatronic, "Freddy unwind rate", 0, 10, 0.01f)]
    public float UnWindRate = 0.06f;
    
    [Setting(Panel.Animatronic, "Max freddy music wind",0f,1f,0.1f) ]
    public float MaxWind = 1f;
    
    [Setting(Panel.Animatronic, "Freddy move wind reset",0f,1f,0.1f) ]
    public float FreddyMoveResetWind = 0.5f;
    
    [Setting(Panel.Animatronic, "Alternative freddy movement")]
    public bool AlternativeFreddy;
    
    
}

public sealed partial class CustomNightSettings
{
    public static readonly (FieldInfo Field, SettingAttribute Attr)[] Settings =
        typeof(CustomNightSettings)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(field => (Field: field, Attr: field.GetCustomAttribute<SettingAttribute>()))
            .Where(x => x.Attr != null)
            .ToArray();
    
    public int GetAi(AnimatronicID animid) => SelectedAiLevels[(int)animid];
    public void SetAi(AnimatronicID animid, int ai) => SelectedAiLevels[(int)animid] = ai;
    
    public int this[AnimatronicID id]
    {
        get => GetAi(id);
        set => SetAi(id, value);
    }
    
    

    private static byte[] Scramble(byte[] data)
    {
        byte[] key = [.. "CN"u8];
        byte[] result = new byte[data.Length];
        for (int i = 0; i < data.Length; i++)
            result[i] = (byte)(data[i] ^ key[i % key.Length]);
        return result;
    }

    public static string SavePath => Path.Combine(AppContext.BaseDirectory, "customnight.save");

    public static readonly JsonSerializerOptions SaveOptions = new()
    {
        IncludeFields = true,
        WriteIndented = false,
    };

    public void Save()
    {
        if (Preset != PresetId.Custom) return;
        
        using MemoryStream buffer = new();
        using (GZipStream gzip = new(buffer, CompressionLevel.Optimal))
            JsonSerializer.Serialize(gzip, this, SaveOptions);

        File.WriteAllBytes(SavePath, Scramble(buffer.ToArray()));
    }

    public static CustomNightSettings Load()
    {
        try
        {
            using MemoryStream buffer = new(Scramble(File.ReadAllBytes(SavePath)));
            using GZipStream gzip = new(buffer, CompressionMode.Decompress);
            return JsonSerializer.Deserialize<CustomNightSettings>(gzip, SaveOptions) ?? new();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to load settings: {e}");
            return new();
        }
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class SettingAttribute(Panel type, string name, float min = 0, float max = 1, float step = 1) : Attribute
{
    public Panel Type { get; } = type;
    public string Name { get; } = name;
    public float Min { get; } = min;
    public float Max { get; } = max;
    public float Step { get; } = step;

    public bool IsToggle(FieldInfo field) => field.FieldType == typeof(bool);

    public float Read(FieldInfo field, object target) => field.GetValue(target) switch
    {
        bool boolvalue  => boolvalue ? 1f : 0f,
        float floatvalue => floatvalue,
        _       => throw new NotSupportedException(field.FieldType.Name)
    };

    public void Write(FieldInfo field, object target, float value)
    {
        if (IsToggle(field)) { field.SetValue(target, value >= 0.5f); return; }

        value = Mathf.Clamp(value, Min, Max);
        if (Step > 0) value = Min + Mathf.Round((value - Min) / Step) * Step;
        field.SetValue(target, value);
    }
}
