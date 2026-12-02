using BepInEx;
using HarmonyLib;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[BepInPlugin(
    "com.github.zgteam233.gunsaw.chineselocalization",
    "Gunsaw Chinese Localization",
    "1.0.0"
)]
public class Plugin : BaseUnityPlugin
{
    private Harmony harmony;

    private void Awake()
    {
        TextLocalization.Initialize(Logger);

        harmony = new Harmony("com.github.zgteam233.gunsaw.chineselocalization");
        PatchTextSetter(typeof(TMP_Text), "TMP_Text");
        PatchTextSetter(typeof(Text), "Unity UI Text");

        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(LocalizeAfterLoad());
        Logger.LogInfo("Gunsaw Chinese Localization loaded.");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (harmony != null)
        {
            harmony.UnpatchSelf();
        }
    }

    private void PatchTextSetter(Type textType, string label)
    {
        var setter = AccessTools.PropertySetter(textType, "text");
        if (setter == null)
        {
            throw new MissingMethodException(textType.FullName, "set_text");
        }

        harmony.Patch(
            setter,
            prefix: new HarmonyMethod(
                typeof(TextLocalization),
                textType == typeof(TMP_Text)
                    ? nameof(TextLocalization.TranslateTmpText)
                    : nameof(TextLocalization.TranslateLegacyText)
            )
        );
        Logger.LogInfo("Installed " + label + " localization hook.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TextLocalization.RefreshFontAssets();
        StartCoroutine(LocalizeAfterLoad());
    }

    private IEnumerator LocalizeAfterLoad()
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        TextLocalization.LocalizeExistingTexts();
    }
}