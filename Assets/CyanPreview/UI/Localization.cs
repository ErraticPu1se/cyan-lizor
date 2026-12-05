using System.Collections.Generic;
using UnityEngine;
namespace CyanPreview
{
    // English text is the stable key and fallback; never translate user names or serialized identifiers.
    public static class Localization
    {
        const string PreferenceKey="Lizor.Language.v1";
        public static string Language { get; private set; }="en";
        public static void SetLanguage(string language) { Language=language=="zh-CN"?"zh-CN":"en"; }
        public static void Load() { SetLanguage(PlayerPrefs.GetString(PreferenceKey,"en")); }
        public static void Select(string language)
        { SetLanguage(language); PlayerPrefs.SetString(PreferenceKey,Language); PlayerPrefs.Save(); }
        static readonly Dictionary<string,string> Chinese=new Dictionary<string,string>
        {
            { "Settings", "设置" },
            { "Pixel font: Fusion Pixel (SIL OFL 1.1). Notices are included with the app.", "像素字体：缝合像素字体（SIL OFL 1.1）。" },
            { "Game folder", "游戏文件夹" },
            { "Language", "语言" },
            { "Back to pets", "返回宠物" },
            { "Pet settings", "宠物设置" },
            { "My pets", "我的宠物" },
            { "Presets", "预设" },
            { "Manage installation", "管理安装" },
            { "About Lizor", "关于 Lizor" },
            { "Cyan and White pets, independent previews, and explicit preset saving.", "支持青蜥蜴与白蜥蜴、独立预览和手动保存预设。" },
            { "Developed by ErraticPu1se.", "由 ErraticPu1se 开发。" },
            { "Author QQ group: ", "作者QQ群：" },
            { "Copy group number", "复制群号" },
            { "Group number copied", "群号已复制" },
            { "Author profile", "作者主页" },
            { "Report a problem", "反馈问题" },
            { "Unofficial fan project. Rain World belongs to Videocult and Akupara Games.", "非官方同人项目。雨世界归 Videocult 和 Akupara Games 所有。" },
            { "Lizor source: Apache-2.0. Game assets are prepared locally from your installation.", "Lizor 源码采用 Apache-2.0 许可证。游戏素材从您的安装目录在本地准备。" },
            { "Licenses and attribution", "许可证与署名" },
            { "Dismiss", "关闭提示" },
            { "No pet selected.", "未选择宠物。" },
            { "Browse new lizard", "预览新蜥蜴" },
            { "Preview", "预览" },
            { "View angle", "视角" },
            { "Overhead", "俯视" },
            { "Appearance ID", "外观 ID" },
            { "Apply ID", "应用 ID" },
            { "Name", "名称" },
            { "Save preset", "保存预设" },
            { "Add to My pets", "添加到我的宠物" },
            { "Three pets maximum. Remove one in My pets to add another.", "最多三只宠物。请先在“我的宠物”中移除一只。" },
            { "Apply the ID to preview it before adding.", "添加前请先应用 ID 并预览。" },
            { "Save as new", "另存为新预设" },
            { "Update preset", "更新预设" },
            { "Choose a pet to edit its settings.", "选择宠物以编辑设置。" },
            { "Desktop size", "桌面大小" },
            { "Small", "小" },
            { "Medium", "中" },
            { "Large", "大" },
            { "XL", "特大" },
            { "Behaviour", "行为" },
            { "Roam independently", "自由行动" },
            { "Explore where I click", "探索点击位置" },
            { "Climbing", "攀爬" },
            { "Edges only", "仅边缘" },
            { "Edges + backgrounds", "边缘与背景" },
            { "Sound", "声音" },
            { "Play sample call", "试听叫声" },
            { "Advanced", "高级" },
            { "Body specifications", "身体参数" },
            { "Personality", "性格" },
            { "Animated preview", "动态预览" },
            { "Save comparison", "保存截图" },
            { "Species: ", "种类：" },
            { "Cyan", "青蜥蜴" },
            { "White", "白蜥蜴" },
            { "Cyan lizard", "青蜥蜴" },
            { "White lizard", "白蜥蜴" },
            { "No pets added.", "尚未添加宠物。" },
            { "Add from presets", "从预设添加" },
            { "Add current preview", "添加当前预览" },
            { "Three pets maximum. Remove one to add another.", "最多三只宠物。请先移除一只再添加。" },
            { "Paused", "已暂停" },
            { "Running", "运行中" },
            { "Stopped", "已停止" },
            { "Remove", "移除" },
            { "Filter", "筛选" },
            { "All", "全部" },
            { "Add", "添加" },
            { "No saved presets for this species.", "此种类尚无已保存的预设。" },
            { "All pets", "所有宠物" },
            { "Mute all sounds", "全部静音" },
            { "Allow fighting", "允许打斗" },
            { "Resume", "继续" },
            { "Pause", "暂停" },
            { "Stop", "停止" },
            { "Start", "启动" },
            { "Quit", "退出" },
            { "An unofficial lizor desktop pet app. Rain World belongs to Videocult and Akupara Games.", "非官方蜥蜴桌面宠物。雨世界归 Videocult 和 Akupara Games 所有。" },
            { "RAIN WORLD INSTALLATION", "雨世界安装" },
            { "Select the folder containing RainWorld_Data. Requires Rain World v1.11.8.", "请选择包含 RainWorld_Data 的文件夹。需要雨世界 v1.11.8。" },
            { "Browse…", "浏览…" },
            { "Detect again", "重新检测" },
            { "Assets are ready. Restart Lizor to change installations.", "素材已就绪。更换安装目录前请重启 Lizor。" },
            { "Choose the game folder, not RainWorld.exe or RainWorld_Data. You can paste a quoted folder path.", "请选择游戏根目录，而非 RainWorld.exe 或 RainWorld_Data。可粘贴带引号的路径。" },
            { "Prepare local game assets", "准备游戏素材" },
            { "Preparing your local reference… Please wait.", "正在准备本地素材…请稍候。" },
            { "Already prepared assets? Reference folder", "已准备素材？参考文件夹" },
            { "Load prepared reference", "加载已准备素材" },
            { "ON", "开" },
            { "OFF", "关" },
            { "Choose the Rain World installation folder.", "请选择雨世界安装文件夹。" },
            { "Importer is not packaged here. In development, run tools/prepare_reference.py; see README.", "未找到素材准备工具。请重新解压完整发行包。开发环境请参阅 README。" },
            { "Restart the app to change reference installations.", "请重启应用后更换参考素材。" },
            { "Looking in Steam libraries…", "正在搜索 Steam 库…" },
            { "Automatic detection failed. Browse to your game folder.", "自动检测失败。请浏览并选择游戏文件夹。" },
            { "No installation found in Steam libraries. Use Browse for another location.", "Steam 库中未找到游戏。请浏览其他位置。" },
            { "Multiple installations found. Check the selected folder or use Browse.", "找到多个安装。请检查所选文件夹或浏览其他位置。" },
            { "Game folder found. Prepare assets below to check version compatibility.", "已找到游戏文件夹。请准备素材以检查版本兼容性。" },
            { "Apply your appearance ID before starting the pet.", "启动宠物前请先应用外观 ID。" },
            { "Start is disabled in Unity Editor. Open the Windows build.", "Unity 编辑器中无法启动。请打开 Windows 构建。" },
            { "Start is disabled while game assets are being prepared.", "准备游戏素材时无法启动。" },
            { "Start is disabled: setup failed. Check the message above and retry.", "无法启动：设置失败。请查看上方提示后重试。" },
            { "Start is disabled until game assets are prepared and an ID is loaded.", "请先准备游戏素材并加载 ID。" },
            { "Enter a whole-number seed or ID.spawner.number.", "请输入整数种子或 ID.spawner.number。" },
            { "Save this lizard as a new preset first.", "请先将此蜥蜴另存为新预设。" },
            { "Save this pet as a new preset first.", "请先将此宠物另存为新预设。" },
            { "Saved: ", "已保存：" },
            { "Saved comparison: ", "截图已保存：" },
            { "Reference import failed: ", "素材准备失败：" },
            { "Folder picker: ", "文件夹选择：" },
            { "Desktop settings: ", "桌面设置：" },
            { "Could not save preferences: ", "无法保存设置：" },
            { "The tray is unavailable. Closing this window will quit Lizor.", "系统托盘不可用。关闭窗口将退出 Lizor。" },
            { "The tray is unavailable: ", "系统托盘不可用：" },
            { "Settings...", "设置…" },
            { "Resume pet", "继续" },
            { "Pause pet", "暂停" },
            { "Sound (all pets)", "声音（所有宠物）" },
            { "Stop desktop pet", "停止" },
            { "Quit Lizor", "退出 Lizor" },
            { "Small (1.0x)", "小（1.0 倍）" },
            { "Medium (1.2x)", "中（1.2 倍）" },
            { "Large (1.5x)", "大（1.5 倍）" },
            { "Extra large (2.0x)", "特大（2.0 倍）" },
            { "Roaming", "自由行动" },
            { "Climbing: Edges only", "攀爬：仅边缘" },
            { "Climbing: Edges + backgrounds", "攀爬：边缘与背景" },
            { "Explore clicks", "探索点击位置" },
            { "Lizor is still running", "Lizor 仍在运行" },
            { "Double-click Liz in the system tray to reopen settings. Right-click it to pause, change sound, or quit.", "双击系统托盘中的 Liz 可重新打开设置。右键可暂停、调整声音或退出。" },
            { "Lizor — paused", "Lizor — 已暂停" },
            { "Lizor — pet running", "Lizor — 运行中" },
            { "Quit to change installation", "退出以更换安装目录" },
            { "Invalid saved pet.", "无效的宠物预设。请检查名称、种类和外观 ID。" },
            { "Saved preferences could not be read. Default settings are in use.", "无法读取已保存设置。正在使用默认设置。" },
            { "Enter a whole-number seed or ID.spawner.number, for example ID.1.12345.", "请输入整数种子或 ID.spawner.number，例如 ID.1.12345。" },
            { "Recovered saved pets from the previous good save.", "已从上一次有效保存中恢复宠物预设。" },
        };
        // Deferred status text can outlive a language switch. Only call this for app messages, never names.
        public static string Message(string message)
        {
            if(message==null) return null;
            foreach(var pair in Chinese)
            {
                if(message==pair.Key || message==pair.Value) return Text(pair.Key);
                if(!pair.Key.EndsWith(": ")) continue;
                if(message.StartsWith(pair.Key,System.StringComparison.Ordinal))
                    return Text(pair.Key)+message.Substring(pair.Key.Length);
                if(message.StartsWith(pair.Value,System.StringComparison.Ordinal))
                    return Text(pair.Key)+message.Substring(pair.Value.Length);
            }
            return message;
        }
        public static string Text(string key)
        { return key!=null && Language=="zh-CN" && Chinese.TryGetValue(key,out var value)?value:key; }
    }
}
