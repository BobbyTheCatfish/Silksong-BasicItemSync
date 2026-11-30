using BasicItemSync.Modules.Mocks;
using BepInEx.Configuration;
using TeamCherry.Localization;
using UnityEngine;

namespace BasicItemSync.Modules;

internal enum ValidLanguage
{
    Default = LanguageCode.N,
	English = LanguageCode.EN,
	Spanish = LanguageCode.ES,
	Portuguese = LanguageCode.PT,
    Afrikaans = LanguageCode.AF,
	Arabic = LanguageCode.AR,
	Basque = LanguageCode.BA,
	Belarusian = LanguageCode.BE,
	Bulgarian = LanguageCode.BG,
	Catalan = LanguageCode.CA,
	Chinese = LanguageCode.ZH,
	Czech = LanguageCode.CS,
	Danish = LanguageCode.DA,
	Dutch = LanguageCode.NL,
	Estonian = LanguageCode.ET,
	Faroese = LanguageCode.FA,
	Finnish = LanguageCode.FI,
	French = LanguageCode.FR,
	German = LanguageCode.DE,
	Greek = LanguageCode.EL,
	Hebrew = LanguageCode.HE,
	Hungarian = LanguageCode.HU,
	Icelandic = LanguageCode.IS,
	Indonesian = LanguageCode.ID,
	Italian = LanguageCode.IT,
	Japanese = LanguageCode.JA,
	Korean = LanguageCode.KO,
	Latvian = LanguageCode.LA,
	Lithuanian = LanguageCode.LT,
	Norwegian = LanguageCode.NO,
	Polish = LanguageCode.PL,
	Romanian = LanguageCode.RO,
	Russian = LanguageCode.RU,
	SerboCroatian = LanguageCode.SH,
	Slovak = LanguageCode.SK,
	Slovenian = LanguageCode.SL,
	Swedish = LanguageCode.SW,
	Thai = LanguageCode.TH,
	Turkish = LanguageCode.TR,
	Ukrainian = LanguageCode.UK,
	Vietnamese = LanguageCode.VI,
	ChineseSimplified = LanguageCode.ZH,
	ChineseTraditional = LanguageCode.ZH_TW
}

internal class ModSettings : IModSettings
{
    public bool InstanceDebugPlayerData => DebugPlayerData;
    public static bool DebugPlayerData => _debugPlayerData?.Value ?? false;
    static ConfigEntry<bool>? _debugPlayerData;

    public static bool DebugPersistentData => _debugPersistentData?.Value ?? false;
    static ConfigEntry<bool>? _debugPersistentData;

    public bool InstanceDebugLogs => DebugLogs;
    public static bool DebugLogs => _debugLogs?.Value ?? false;
    static ConfigEntry<bool>? _debugLogs;

    public static ValidLanguage PreferredLanguage => _preferredLanguage?.Value ?? ValidLanguage.Default;
    static ConfigEntry<ValidLanguage>? _preferredLanguage;

    public static void Init(ConfigFile config)
    {
        _preferredLanguage = config.Bind("Language", "Preferred Language", ValidLanguage.Default);
        _debugLogs = config.Bind("Logs", "Debug Logs", true);
        _debugPlayerData = config.Bind("Logs", "PlayerData Logs", false);
        _debugPersistentData = config.Bind("Logs", "PersistentData Logs", false);
    }
}
