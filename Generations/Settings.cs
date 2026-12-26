using System;
using Menu.Remix.MixedUI;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private FamilyOptions options;
        private int PregnancyCycles => options?.Pregnancy.Value ?? Math.Max(1, duration.Value);
        private int GrowthCycles => options?.Growth.Value ?? Math.Max(1, adultCycles.Value);

        private void RegisterSettings()
        {
            // Older installations may have both untouched 0.5.0 defaults in BepInEx.
            bool legacy = duration.Value == 3 && adultCycles.Value == 10;
            var oi = new FamilyOptions(legacy ? 10 : duration.Value, legacy ? 20 : adultCycles.Value);
            options = MachineConnector.SetRegisteredOI("rainworld.generations", oi) ? oi : null;
            Logger.LogInfo($"Remix registered={options != null}, pregnancy={PregnancyCycles}, growth={GrowthCycles}");
        }

        private sealed class FamilyOptions : OptionInterface
        {
            internal readonly Configurable<int> Pregnancy, Growth;
            internal FamilyOptions(int pregnancy, int growth)
            {
                Pregnancy = config.Bind("pregnancyCycles", Mathf.Clamp(pregnancy, 1, 100), new ConfigAcceptableRange<int>(1, 100));
                Growth = config.Bind("growthCycles", Mathf.Clamp(growth, 1, 100), new ConfigAcceptableRange<int>(1, 100));
            }
            public override void Initialize()
            {
                base.Initialize();
                bool zh = RWCustom.Custom.rainWorld.inGameTranslator.currentLanguage == InGameTranslator.LanguageID.Chinese;
                var tab = new OpTab(this, zh ? "家庭" : "Family");
                Tabs = new[] { tab };
                tab.AddItems(
                    new OpLabel(45, 525, "Generations", true),
                    new OpLabel(45, 440, zh ? "妊娠周期（下次受孕生效）" : "Pregnancy cycles (next pregnancy)", false),
                    new OpUpdown(Pregnancy, new Vector2(410, 436), 120),
                    new OpLabel(45, 365, zh ? "幼崽成年周期" : "Cycles to adulthood", false),
                    new OpUpdown(Growth, new Vector2(410, 361), 120),
                    new OpLabel(45, 280, zh ? "按成功冬眠次数计算，范围 1–100。成年后不会变回幼崽。" :
                        "1–100 successful sleeps. Adults stay adults.", false));
            }
        }
    }
}

