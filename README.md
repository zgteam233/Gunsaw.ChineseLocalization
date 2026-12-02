# Gunsaw Chinese Localization

A BepInEx 5 plugin that translates Gunsaw's Unity UI text at runtime without
modifying the game's assemblies or asset files.

## Build

The project expects the game at `C:\gunsaw-demo-win` and BepInEx 5 under that
directory. Build with:

```powershell
dotnet build .\Gunsaw.ChineseLocalization.slnx -c Release
```

The build output contains the plugin DLL, `zh_cn.json`, and the `Fonts` folder.
Copy all of them together into a folder under the game's `BepInEx\plugins`
directory to install.

## Scope and fonts

The plugin hooks TextMeshPro and Unity UI text assignments and scans loaded
scenes for serialized text. Its translation catalog is in `TextLocalization.cs`.
The initial catalog covers the known menu, HUD, interaction, and mission-result
strings; additional scene-specific wording can be added there as it is found.
Text baked into images is not accessible to this runtime text hook.

The plugin bundles Noto Sans SC under the SIL Open Font License and builds a
dynamic TextMeshPro fallback at runtime. Unity UI text uses the same bundled
font. The license is included as `Fonts\OFL.txt`; the upstream font is from
[Google Fonts](https://github.com/google/fonts/tree/main/ofl/notosanssc).