using BepInEx.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class TextLocalization
{
    private static readonly Dictionary<string, string> Translations = new Dictionary<string, string>(StringComparer.Ordinal);

    private static ManualLogSource logger;
    private static TranslationCatalog catalog;
    private static Font chineseFont;
    private static TMP_FontAsset chineseFontAsset;
    private static bool fontWarningLogged;
    private static bool fontAssetsSearched;
    private static bool fontLoadAttempted;

    internal static void Initialize(ManualLogSource pluginLogger)
    {
        logger = pluginLogger;

        string pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string translationPath = Path.Combine(pluginDirectory, "zh_cn.json");
        if (!File.Exists(translationPath))
        {
            throw new FileNotFoundException("The zh_cn.json translation catalog is missing.", translationPath);
        }

        catalog = JsonConvert.DeserializeObject<TranslationCatalog>(File.ReadAllText(translationPath));
        if (catalog == null || catalog.entries == null || catalog.entries.Length == 0)
        {
            throw new InvalidDataException("The zh_cn.json translation catalog is invalid or contains no entries.");
        }

        foreach (TranslationEntry entry in catalog.entries)
        {
            if (entry == null || string.IsNullOrEmpty(entry.source) || entry.translation == null)
            {
                throw new InvalidDataException("Every translation entry must have a source and translation.");
            }

            Translations.Add(entry.source, entry.translation);
        }

        catalog.prefixRules = catalog.prefixRules ?? new TranslationRule[0];
        catalog.suffixRules = catalog.suffixRules ?? new TranslationRule[0];
        catalog.patterns = catalog.patterns ?? new TranslationPattern[0];
        ValidateRules(catalog.prefixRules);
        ValidateRules(catalog.suffixRules);
        ValidatePatterns(catalog.patterns);

        logger.LogInfo("Loaded " + Translations.Count + " localization catalog entries.");
    }

    internal static void TranslateTmpText(TMP_Text __instance, ref string value)
    {
        value = Translate(value);
        if (ContainsChinese(value))
        {
            AddChineseFallback(__instance);
        }
    }

    internal static void TranslateLegacyText(Text __instance, ref string value)
    {
        value = Translate(value);
        if (ContainsChinese(value))
        {
            EnsureChineseFont();
            if (chineseFont != null)
            {
                __instance.font = chineseFont;
            }
        }
    }

    internal static void LocalizeExistingTexts()
    {
        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text == null || !text.gameObject.scene.IsValid())
            {
                continue;
            }

            string localized = Translate(text.text);
            if (localized != text.text)
            {
                text.text = localized;
            }

            if (ContainsChinese(text.text))
            {
                AddChineseFallback(text);
            }
        }

        foreach (Text text in Resources.FindObjectsOfTypeAll<Text>())
        {
            if (text == null || !text.gameObject.scene.IsValid())
            {
                continue;
            }

            string localized = Translate(text.text);
            if (localized != text.text)
            {
                text.text = localized;
            }

            if (ContainsChinese(text.text))
            {
                EnsureChineseFont();
                if (chineseFont != null)
                {
                    text.font = chineseFont;
                }
            }
        }
    }

    internal static void RefreshFontAssets()
    {
        fontAssetsSearched = false;
    }

    private static string Translate(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        if (Translations.TryGetValue(value, out string translated) && !string.IsNullOrEmpty(translated))
        {
            return translated;
        }

        foreach (TranslationPattern pattern in catalog.patterns)
        {
            if (!string.IsNullOrEmpty(pattern.translation)
                && value.StartsWith(pattern.prefix, StringComparison.Ordinal)
                && value.EndsWith(pattern.suffix, StringComparison.Ordinal)
                && value.Length >= pattern.prefix.Length + pattern.suffix.Length)
            {
                int contentLength = value.Length - pattern.prefix.Length - pattern.suffix.Length;
                string content = value.Substring(pattern.prefix.Length, contentLength);
                return pattern.translation.Replace("{0}", Translate(content));
            }
        }

        foreach (TranslationRule rule in catalog.prefixRules)
        {
            if (!string.IsNullOrEmpty(rule.translation)
                && value.StartsWith(rule.source, StringComparison.Ordinal))
            {
                return rule.translation + Translate(value.Substring(rule.source.Length));
            }
        }

        foreach (TranslationRule rule in catalog.suffixRules)
        {
            if (!string.IsNullOrEmpty(rule.translation)
                && value.EndsWith(rule.source, StringComparison.Ordinal))
            {
                return value.Substring(0, value.Length - rule.source.Length) + rule.translation;
            }
        }

        int lineBreak = value.LastIndexOf('\n');
        if (lineBreak >= 0)
        {
            string status = value.Substring(lineBreak + 1);
            if (Translations.TryGetValue(status, out string translatedStatus) && !string.IsNullOrEmpty(translatedStatus))
            {
                return value.Substring(0, lineBreak + 1) + translatedStatus;
            }
        }

        return value;
    }

    private static void AddChineseFallback(TMP_Text text)
    {
        EnsureChineseFont();
        if (chineseFontAsset == null)
        {
            return;
        }

        TMP_FontAsset currentFont = text.font;
        if (currentFont == null)
        {
            text.font = chineseFontAsset;
            return;
        }

        if (currentFont.fallbackFontAssetTable == null)
        {
            currentFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
        }

        if (!currentFont.fallbackFontAssetTable.Contains(chineseFontAsset))
        {
            currentFont.fallbackFontAssetTable.Add(chineseFontAsset);
        }
    }

    private static void EnsureChineseFont()
    {
        if (!fontLoadAttempted)
        {
            fontLoadAttempted = true;
            string pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string fontPath = Path.Combine(pluginDirectory, "Fonts", "NotoSansSC.ttf");
            if (File.Exists(fontPath))
            {
                chineseFont = new Font(fontPath);
                if (chineseFont != null)
                {
                    chineseFontAsset = TMP_FontAsset.CreateFontAsset(chineseFont);
                    if (chineseFontAsset != null)
                    {
                        chineseFontAsset.name = "Gunsaw Noto Sans SC";
                        logger.LogInfo("Loaded bundled Noto Sans SC as a dynamic TextMeshPro font.");
                    }
                }
            }

            if (chineseFontAsset == null)
            {
                FindLoadedChineseFontAsset();
            }

            if (chineseFont == null)
            {
                chineseFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
                    32
                );
            }
        }

        if (fontWarningLogged)
        {
            return;
        }

        if (chineseFontAsset == null)
        {
            logger.LogWarning("No usable Chinese TextMeshPro font asset was found; TMP text may show missing glyphs.");
            fontWarningLogged = true;
        }

        if (chineseFont == null)
        {
            logger.LogWarning("No Chinese system font was found; Unity UI text may show missing glyphs.");
            fontWarningLogged = true;
        }
    }

    private static void FindLoadedChineseFontAsset()
    {
        if (fontAssetsSearched)
        {
            return;
        }

        fontAssetsSearched = true;
        foreach (TMP_FontAsset candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (candidate != null && candidate.HasCharacter('中'))
            {
                chineseFontAsset = candidate;
                return;
            }
        }
    }

    private static void ValidateRules(TranslationRule[] rules)
    {
        foreach (TranslationRule rule in rules)
        {
            if (rule == null || string.IsNullOrEmpty(rule.source) || rule.translation == null)
            {
                throw new InvalidDataException("Every prefix and suffix rule needs a source and translation.");
            }
        }
    }

    private static void ValidatePatterns(TranslationPattern[] patterns)
    {
        foreach (TranslationPattern pattern in patterns)
        {
            if (pattern == null
                || string.IsNullOrEmpty(pattern.prefix)
                || string.IsNullOrEmpty(pattern.suffix)
                || pattern.translation == null
                || (pattern.translation.Length > 0 && !pattern.translation.Contains("{0}")))
            {
                throw new InvalidDataException("Every translation pattern needs a prefix, suffix, and {0} template.");
            }
        }
    }

    private static bool ContainsChinese(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        foreach (char character in value)
        {
            if ((character >= '\u3400' && character <= '\u9FFF')
                || (character >= '\uF900' && character <= '\uFAFF'))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class TranslationCatalog
{
    public TranslationEntry[] entries { get; set; }
    public TranslationRule[] prefixRules { get; set; }
    public TranslationRule[] suffixRules { get; set; }
    public TranslationPattern[] patterns { get; set; }
}

public sealed class TranslationEntry
{
    public string source { get; set; }
    public string translation { get; set; }
}

public sealed class TranslationRule
{
    public string source { get; set; }
    public string translation { get; set; }
}

public sealed class TranslationPattern
{
    public string prefix { get; set; }
    public string suffix { get; set; }
    public string translation { get; set; }
}
