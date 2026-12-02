using BepInEx;
using UnityEngine;

[BepInPlugin(
    "com.gunsaw.mods.test",
    "Gunsaw Test Mod",
    "1.0.0"
)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        Logger.LogInfo("Gunsaw Test Mod loaded!");

        Logger.LogInfo(
            "Unity version: " + Application.unityVersion
        );
    }
}