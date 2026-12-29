using System.Text.Json;
using System.Text.Json.Serialization;

namespace TowerDefense;

public sealed class GamePreferences
{
    static readonly string[] Languages = { "pt-br", "en", "es" };
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public bool SoundEnabled { get; set; } = true;
    public bool VibrationEnabled { get; set; } = true;
    public string Language { get; set; } = "pt-br";
    [JsonIgnore]
    public string Warning { get; private set; } = "";

    public static GamePreferences Load(string path)
    {
        if (path == null || !File.Exists(path)) return new GamePreferences();

        try
        {
            var preferences = JsonSerializer.Deserialize<GamePreferences>(File.ReadAllText(path)) ?? new GamePreferences();
            if (!Languages.Contains(preferences.Language, StringComparer.OrdinalIgnoreCase))
                preferences.Language = "pt-br";
            preferences.Language = preferences.Language.ToLowerInvariant();
            return preferences;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new GamePreferences { Warning = "NAO FOI POSSIVEL LER AS CONFIGURACOES" };
        }
    }

    public void Save(string path)
    {
        if (path == null) return;

        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
            Warning = "";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Warning = "NAO FOI POSSIVEL SALVAR AS CONFIGURACOES";
        }
    }

    public void CycleLanguage(int direction)
    {
        int index = Array.IndexOf(Languages, Language);
        if (index < 0) index = 0;
        Language = Languages[(index + direction + Languages.Length) % Languages.Length];
    }

    public string Text(string key) => Language switch
    {
        "en" => key switch
        {
            "title" => "BARRIERS KINGDOM",
            "continue" => "CONTINUE",
            "new_game" => "NEW GAME",
            "options" => "OPTIONS",
            "sound" => "SOUND",
            "vibration" => "VIBRATION",
            "language" => "LANGUAGE",
            "enabled" => "ON",
            "disabled" => "OFF",
            "continue_hint" => "CONTINUE YOUR SAVED CITY",
            "new_game_hint" => "START A NEW CITY",
            "no_save" => "NO SAVED GAME YET",
            _ => key,
        },
        "es" => key switch
        {
            "title" => "REINO DE LAS BARRERAS",
            "continue" => "CONTINUAR",
            "new_game" => "NUEVA PARTIDA",
            "options" => "OPCIONES",
            "sound" => "SONIDO",
            "vibration" => "VIBRACION",
            "language" => "IDIOMA",
            "enabled" => "SI",
            "disabled" => "NO",
            "continue_hint" => "CONTINUA TU CIUDAD GUARDADA",
            "new_game_hint" => "INICIA UNA NUEVA CIUDAD",
            "no_save" => "AUN NO HAY PARTIDA GUARDADA",
            _ => key,
        },
        _ => key switch
        {
            "title" => "REINO DAS BARREIRAS",
            "continue" => "CONTINUAR",
            "new_game" => "NOVO JOGO",
            "options" => "OPCOES",
            "sound" => "SOM",
            "vibration" => "VIBRACAO",
            "language" => "IDIOMA",
            "enabled" => "LIGADO",
            "disabled" => "DESLIGADO",
            "continue_hint" => "CONTINUE SUA CIDADE SALVA",
            "new_game_hint" => "INICIE UMA NOVA CIDADE",
            "no_save" => "NENHUM JOGO SALVO AINDA",
            _ => key,
        },
    };
}
