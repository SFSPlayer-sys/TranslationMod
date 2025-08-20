using HarmonyLib;
using ModLoader;

namespace Translation
{
    public class Main : Mod
    {
        public override string ModNameID => "Translation";
        public override string DisplayName => "Translation";
        public override string Author => "SFSGamer";
        public override string MinimumGameVersionNecessary => "1.5.10.2";
        public override string ModVersion => "v1.0.1";
        public override string Description => "Manually modify the settings file to use a custom language.";
        public override string IconLink => "https://youke1.picui.cn/s1/2025/08/20/68a5af858b814.png";

        static Harmony patcher;

        public override void Load()
        {
            patcher = new Harmony("Translation.Main");
            patcher.PatchAll();
        }
    }
} 