using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

// The one save document, as JSON under one PlayerPrefs key.
public static class SaveStore
{
    // A build's key: one install, one save.
    private const string SharedKey = "mimicGobble.save.v1";

    private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        Converters = { new StringEnumConverter() },
        NullValueHandling = NullValueHandling.Include,
    };

#if UNITY_EDITOR
    // Every Editor of this game keeps its PlayerPrefs in one place (they are keyed by company and product name alone), so
    // two checkouts of the game open side by side read and wrote one save (2026-12-16): an older checkout's guide (14
    // steps) marked this one's (11) done, and each dropped the fields it did not know as it wrote the save back (the runes
    // and the skill tree here, the equipment there). In the Editor the save sits under a key of this checkout's own; the
    // first time, it starts from the shared save (once per checkout, an EditorPrefs flag: Clear All PlayerPrefs then
    // starts it fresh, not from another checkout's save again).
    private static string _key;

    public static string Key => _key ?? (_key = CheckoutKey());

    private static string CheckoutKey()
    {
        string own = SharedKey + "@" + Hash128.Compute(Application.dataPath.ToLowerInvariant()).ToString().Substring(0, 8);
        string adopted = "Mimic.SaveAdopted." + own;
        if (!UnityEditor.EditorPrefs.GetBool(adopted, false))
        {
            UnityEditor.EditorPrefs.SetBool(adopted, true);
            if (!PlayerPrefs.HasKey(own) && PlayerPrefs.HasKey(SharedKey))
            {
                PlayerPrefs.SetString(own, PlayerPrefs.GetString(SharedKey));
                PlayerPrefs.Save();
            }
        }
        return own;
    }
#else
    public static string Key => SharedKey;
#endif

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
