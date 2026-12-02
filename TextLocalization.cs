using BepInEx.Logging;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class TextLocalization
{
    private static readonly Dictionary<string, string> Translations = CreateTranslations();

    private static ManualLogSource logger;
    private static Font chineseFont;
    private static TMP_FontAsset chineseFontAsset;
    private static bool fontWarningLogged;
    private static bool fontAssetsSearched;
    private static bool systemFontCreated;

    internal static void Initialize(ManualLogSource pluginLogger)
    {
        logger = pluginLogger;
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

        if (Translations.TryGetValue(value, out string translated))
        {
            return translated;
        }

        if (value.StartsWith("Enemies: ", StringComparison.Ordinal))
        {
            return "敌人：" + value.Substring("Enemies: ".Length);
        }

        if (value.StartsWith("Damage ratio: ", StringComparison.Ordinal))
        {
            return "伤害率：" + value.Substring("Damage ratio: ".Length);
        }

        if (value.StartsWith("Accuracy: ", StringComparison.Ordinal))
        {
            return "命中率：" + value.Substring("Accuracy: ".Length);
        }

        if (value.StartsWith("Headshot ratio: ", StringComparison.Ordinal))
        {
            return "爆头率：" + value.Substring("Headshot ratio: ".Length);
        }

        if (value.StartsWith("Total performance:", StringComparison.Ordinal))
        {
            return "综合表现：" + value.Substring("Total performance:".Length);
        }

        if (value.StartsWith("Species: ", StringComparison.Ordinal))
        {
            return "物种：" + Translate(value.Substring("Species: ".Length));
        }

        if (value.StartsWith("Binding to <color=\"red\">", StringComparison.Ordinal)
            && value.EndsWith("</color>\nPress Escape to cancel", StringComparison.Ordinal))
        {
            string key = value.Substring(
                "Binding to <color=\"red\">".Length,
                value.Length - "Binding to <color=\"red\">".Length - "</color>\nPress Escape to cancel".Length
            );
            return "正在绑定 <color=\"red\">" + key + "</color>\n按 Esc 取消";
        }

        if (value.StartsWith("Aim speed: ", StringComparison.Ordinal))
        {
            return "瞄准速度：" + value.Substring("Aim speed: ".Length);
        }

        if (value.StartsWith("Reload speed: ", StringComparison.Ordinal))
        {
            return "装填速度：" + value.Substring("Reload speed: ".Length);
        }

        if (value.StartsWith("Move speed: ", StringComparison.Ordinal))
        {
            return "移动速度：" + value.Substring("Move speed: ".Length);
        }

        if (value.StartsWith("Health: ", StringComparison.Ordinal))
        {
            return "生命值：" + value.Substring("Health: ".Length);
        }

        if (value.StartsWith("Lung capacity: ", StringComparison.Ordinal))
        {
            return "肺活量：" + value.Substring("Lung capacity: ".Length);
        }

        if (value.StartsWith("Noticeability: ", StringComparison.Ordinal))
        {
            return "显眼程度：" + value.Substring("Noticeability: ".Length);
        }

        if (value.StartsWith("Jump force: ", StringComparison.Ordinal))
        {
            return "跳跃力：" + value.Substring("Jump force: ".Length);
        }

        if (value.StartsWith("Run force: ", StringComparison.Ordinal))
        {
            return "奔跑力：" + value.Substring("Run force: ".Length);
        }

        if (value.StartsWith("Kick damage: ", StringComparison.Ordinal))
        {
            return "踢击伤害：" + value.Substring("Kick damage: ".Length);
        }

        if (value.StartsWith("Swim speed: ", StringComparison.Ordinal))
        {
            return "游泳速度：" + value.Substring("Swim speed: ".Length);
        }

        if (value.StartsWith("The song playing is ", StringComparison.Ordinal))
        {
            return "正在播放：" + value.Substring("The song playing is ".Length);
        }

        if (value.StartsWith("Damaged ", StringComparison.Ordinal))
        {
            return "受损：" + Translate(value.Substring("Damaged ".Length));
        }

        if (value.StartsWith("Critical ", StringComparison.Ordinal))
        {
            return "严重受损：" + Translate(value.Substring("Critical ".Length));
        }

        if (value.StartsWith("Disabled ", StringComparison.Ordinal))
        {
            return "已瘫痪：" + Translate(value.Substring("Disabled ".Length));
        }

        if (value.EndsWith(" species unlocked", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " species unlocked".Length) + " 个物种已解锁";
        }

        if (value.EndsWith(" deaths", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " deaths".Length) + " 次死亡";
        }

        if (value.EndsWith(" kills", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " kills".Length) + " 次击杀";
        }

        if (value.EndsWith(" shots fired", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " shots fired".Length) + " 发子弹";
        }

        if (value.EndsWith(" seconds", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " seconds".Length) + " 秒";
        }

        if (value.EndsWith(" rounds", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - " rounds".Length) + " 发";
        }

        if (value.EndsWith("FPS", StringComparison.Ordinal))
        {
            return value.Substring(0, value.Length - "FPS".Length) + " 帧/秒";
        }

        if (value.StartsWith("Press ", StringComparison.Ordinal) && value.EndsWith(" to start", StringComparison.Ordinal))
        {
            return "按 " + value.Substring("Press ".Length, value.Length - "Press ".Length - " to start".Length) + " 开始";
        }

        return TranslateStatusLine(value);
    }

    private static string TranslateStatusLine(string value)
    {
        int lineBreak = value.LastIndexOf('\n');
        if (lineBreak < 0)
        {
            return value;
        }

        string status = value.Substring(lineBreak + 1);
        if (Translations.TryGetValue(status, out string translatedStatus))
        {
            return value.Substring(0, lineBreak + 1) + translatedStatus;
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
        if (chineseFontAsset == null && !fontAssetsSearched)
        {
            fontAssetsSearched = true;
            foreach (TMP_FontAsset candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (candidate != null && candidate.HasCharacter('中'))
                {
                    chineseFontAsset = candidate;
                    break;
                }
            }
        }

        if (!systemFontCreated)
        {
            systemFontCreated = true;
            chineseFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC" },
                32
            );
        }

        if (!fontWarningLogged && (chineseFontAsset == null || chineseFont == null))
        {
            fontWarningLogged = true;
            if (chineseFontAsset == null)
            {
                logger.LogWarning("No loaded TextMeshPro font contains Chinese glyphs; TMP text may show missing glyphs.");
            }

            if (chineseFont == null)
            {
                logger.LogWarning("No Chinese system font was found; Unity UI text may show missing glyphs.");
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

    private static Dictionary<string, string> CreateTranslations()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Albino", "白化种" },
            { "Weak, frail and unfit for combat\nBasically hard mode", "虚弱、脆弱，不适合战斗\n基本上就是困难模式" },
            { "Swap into this character to unlock them", "切换到该角色即可解锁" },
            { "Has gills", "拥有鳃" },
            { "Fast swimmer", "擅长游泳" },
            { "Cloak varies", "隐蔽性因情况而异" },
            { "Press SPACE to start", "按空格键开始" },
            { "Mission locked\nComplete the previous mission to unlock", "关卡未解锁\n完成上一关以解锁" },
            { "Enemies: ", "敌人：" },
            { "ass", "差劲" },
            { "Damage ratio: ", "伤害率：" },
            { "Accuracy: ", "命中率：" },
            { "Headshot ratio: ", "爆头率：" },
            { "Total performance:", "综合表现：" },
            { "Your performance is undesirable.", "表现不理想。" },
            { "You can do better.", "你可以做得更好。" },
            { "Not terrible.", "还不算太差。" },
            { "Not bad.", "不错。" },
            { "Kill all for rank U\n& don't die twice", "击杀所有敌人以获得 U 级\n且不能死亡两次" },
            { "Finish on brutal mode for rank X", "在残酷难度下完成以获得 X 级" },
            { "Well done.", "干得漂亮。" },
            { "SWAP OUT", "切出" },
            { "SWAP LAST", "切换至上一个" },
            { "SWAP ALPHA", "切换至阿尔法" },
            { "cheater.", "作弊者。" },
            { "Dead Enemy", "已死亡的敌人" },
            { "Unconscious enemy", "昏迷的敌人" },
            { "Dying enemy", "濒死的敌人" },
            { "Fighting Enemy", "战斗中的敌人" },
            { "Alert Enemy", "警觉的敌人" },
            { "Inactive Enemy", "未警觉的敌人" },
            { "Dead Ally", "已死亡的队友" },
            { "Ally", "队友" },
            { "CLICK TO SWAP", "点击切换" },
            { "CANNOT SWAP", "无法切换" },
            { "Engine hydrolocked", "发动机进水熄火" },
            { "Dislodged piece of metal", "脱落的金属部件" },
            { "DECEASED", "死亡" },
            { "KNOCKED OUT", "昏迷" },
            { "DOWNED", "倒地" },
            { "LEG INJURY", "腿部受伤" },
            { "K/O", "昏迷" },
            { "Nothing is playing.", "当前没有播放曲目。" },
            { "Not binding anything", "未绑定任何按键" },
            { "ID", "编号" },
            { "Force", "力度" },
            { "Target ID", "目标编号" },
            { "--", "--" },
            { "BADLANDS", "荒地" },
            { "FROSTBURN", "霜燃之地" },
            { "UNKNOWN", "未知" },
            { "// CHAPTER 1 //\n// BADLANDS //", "// 第 1 章 //\n// 荒地 //" },
            { "// CHAPTER 2 //\n// FROSTBURN //", "// 第 2 章 //\n// 霜燃之地 //" },
            { "// CHAPTER ? //\n// UNKNOWN //", "// 第 ? 章 //\n// 未知 //" },
            { "Enemies", "敌人" },
            { "Start", "开始" },
            { "Play", "游玩" },
            { "Continue", "继续" },
            { "Resume", "继续游戏" },
            { "Options", "选项" },
            { "Settings", "设置" },
            { "Controls", "控制" },
            { "Back", "返回" },
            { "Quit", "退出" },
            { "Credits", "制作人员" },
            { "Level Select", "选择关卡" },
            { "Character Select", "选择角色" },
            { "Restart", "重新开始" },
            { "Return to Menu", "返回主菜单" },
            { "Pause", "暂停" },
            { "Paused", "已暂停" },
            { "Main Menu", "主菜单" },
            { "New Game", "新游戏" },
            { "Exit", "退出" },
            { "Retry", "重试" },
            { "Return", "返回" },
            { "Next", "下一个" },
            { "Previous", "上一个" },
            { "Yes", "是" },
            { "No", "否" },
            { "On", "开启" },
            { "Off", "关闭" },
            { "Easy", "简单" },
            { "Normal", "普通" },
            { "Hard", "困难" },
            { "Brutal", "残酷" },
            { "Audio", "音频" },
            { "Video", "画面" },
            { "Gameplay", "游戏设置" },
            { "Apply", "应用" },
            { "Save", "保存" },
            { "Delete", "删除" },
            { "Unlocked", "已解锁" },
            { "Locked", "未解锁" },
            { "Loading...", "正在加载……" },
            { "Press any key", "按任意键" },
            { "Press Escape to cancel", "按 Esc 取消" },
            { "Move", "移动" },
            { "Jump", "跳跃" },
            { "Fire", "射击" },
            { "Reload", "装填" },
            { "Use", "使用" },
            { "Interact", "交互" },
            { "Slow Motion", "慢动作" },
            { "Deaths", "死亡次数" },
            { "Kills", "击杀数" },
            { "Shots Fired", "射击数" },
            { "seconds", "秒" }
        };
    }
}
