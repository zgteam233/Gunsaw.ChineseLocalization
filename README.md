# Gunsaw Chinese Localization

A BepInEx 5 plugin that translates Gunsaw's Unity UI text at runtime without
modifying the game's assemblies or asset files.

## Build

The project expects the game at `C:\gunsaw-demo-win` and BepInEx 5 under that
directory. Build with:

```powershell
dotnet build .\Gunsaw.ChineseLocalization.slnx -c Release
```

The plugin assembly is written to
`bin\Release\netstandard2.0\Gunsaw.Mods.dll`. Copy it into the game's
`BepInEx\plugins` folder to install.

## Scope and fonts

The plugin hooks TextMeshPro and Unity UI text assignments and scans loaded
scenes for serialized text. Its translation catalog is in `TextLocalization.cs`.
The initial catalog covers the known menu, HUD, interaction, and mission-result
strings; additional scene-specific wording can be added there as it is found.
Text baked into images is not accessible to this runtime text hook.

Legacy Unity UI text uses an installed system font (Microsoft YaHei, SimHei, or
Noto Sans CJK SC). TextMeshPro uses a CJK-capable TMP font asset already loaded
by the game; the plugin will not convert OS fonts into TMP assets because those
fonts do not include the font data TMP requires. If no suitable TMP asset is
loaded, BepInEx logs a warning and Chinese TMP glyphs may be missing.