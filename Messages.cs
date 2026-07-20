using System.Text.Json;

public class Messages
{
    private static readonly string[] SupportedLanguages = { "English", "Spanish", "French", "Italian" };

    public string CurrentLanguage { get; set; }

    private Dictionary<string, string> _dictionary = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _raceMap = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _occupationMap = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _displayRaceMap = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _displayOccupationMap = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _displayWeaponMap = new(StringComparer.OrdinalIgnoreCase);

    public Messages()
    {
        CurrentLanguage = "English";
    }

    // Sets the language and loads its dictionaries in one step, so the two
    // can never drift out of sync.
    public Messages(string language)
    {
        if (!IsValidLanguage(language))
            throw new ArgumentException($"Unsupported language: '{language}'", nameof(language));

        CurrentLanguage = language.Trim();
        ReadDictionary();
    }

    public bool IsValidLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return false;
        return SupportedLanguages.Contains(language.Trim());
    }

    public void SetCurrentLanguage(string language)
    {
        CurrentLanguage = language;
    }

    public void ReadDictionary()
    {
        string jsonPath = Path.Combine(AppContext.BaseDirectory, "language_data.json");

        if (!File.Exists(jsonPath))
            throw new FileNotFoundException(
                $"Could not find language_data.json at {jsonPath}. " +
                "Check that CopyToOutputDirectory is set in the .csproj.", jsonPath);

        string jsonText = File.ReadAllText(jsonPath);
        using JsonDocument doc = JsonDocument.Parse(jsonText);

        if (!doc.RootElement.TryGetProperty(CurrentLanguage, out JsonElement langSection))
            throw new InvalidOperationException(
                $"Language '{CurrentLanguage}' not found in language_data.json. " +
                $"Available: {string.Join(", ", SupportedLanguages)}");

        _dictionary = LoadMap(langSection, "dictionary", CurrentLanguage);
        _raceMap = LoadMap(langSection, "raceMap", CurrentLanguage);
        _occupationMap = LoadMap(langSection, "occupationMap", CurrentLanguage);
        _displayRaceMap = LoadMap(langSection, "displayRaceMap", CurrentLanguage);
        _displayOccupationMap = LoadMap(langSection, "displayOccupationMap", CurrentLanguage);
        _displayWeaponMap = LoadMap(langSection, "displayWeaponMap", CurrentLanguage);
    }

    private static Dictionary<string, string> LoadMap(
        JsonElement langSection, string propertyName, string language)
    {
        if (!langSection.TryGetProperty(propertyName, out JsonElement mapElement))
            throw new InvalidOperationException(
                $"Missing '{propertyName}' section for language '{language}' in language_data.json.");

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (JsonProperty entry in mapElement.EnumerateObject())
            map[entry.Name] = entry.Value.GetString() ?? string.Empty;

        return map;
    }

    public string GetMessage(string key)
    {
        return _dictionary.TryGetValue(key, out string? message) ? message : $"[{key}]";
    }

    public bool IsValidRace(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        return _raceMap.ContainsKey(input.Trim());
    }

    public string NormalizeRace(string input)
    {
        return _raceMap.TryGetValue(input.Trim(), out string? canonical) ? canonical : input;
    }

    public bool IsValidOccupation(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        return _occupationMap.ContainsKey(input.Trim());
    }

    public string NormalizeOccupation(string input)
    {
        return _occupationMap.TryGetValue(input.Trim(), out string? canonical) ? canonical : input;
    }

    public string TranslateRaceForDisplay(string race)
    {
        return _displayRaceMap.TryGetValue(race, out string? translated) ? translated : race;
    }

    public string TranslateOccupationForDisplay(string occupation)
    {
        return _displayOccupationMap.TryGetValue(occupation, out string? translated) ? translated : occupation;
    }

    public string TranslateWeaponForDisplay(string weaponType)
    {
        return _displayWeaponMap.TryGetValue(weaponType, out string? translated) ? translated : weaponType;
    }
}
