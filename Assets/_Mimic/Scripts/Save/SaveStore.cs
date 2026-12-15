using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

// The one save document, as JSON under one PlayerPrefs key.
public static class SaveStore
{
    private const string Key = "mimicGobble.save.v1";

    private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        Converters = { new StringEnumConverter() },
        NullValueHandling = NullValueHandling.Include,
    };

    public static SaveFile Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return new SaveFile();
        try
        {
            return JsonConvert.DeserializeObject<SaveFile>(json, Settings) ?? new SaveFile();
        }
        catch (JsonException e)
        {
            Debug.LogWarning("[Save] unreadable save, starting fresh: " + e.Message);
            return new SaveFile();
        }
    }

    public static void Write(SaveFile save)
    {
        PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(save, Settings));
        PlayerPrefs.Save();
    }
}
