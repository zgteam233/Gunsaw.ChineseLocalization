using BepInEx;
using UnityEngine;

[BepInPlugin(
    "com.github.zgteam233.gunsaw.chineselocalization",
    "Gunsaw Chinese Localization",
    "1.0.0"
)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        Logger.LogInfo("Gunsaw Chinese Localization loaded!");

        Logger.LogInfo(
            "Unity version: " + Application.unityVersion
        );
    }
}