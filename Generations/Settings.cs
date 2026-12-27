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

        private int EncounterChance => options?.Encounter.Value ?? Mathf.Clamp(spawnChance.Value, 0, 100);
        private bool ChoosePlayerCarrier()
        {
            int mode = options?.Carrier.Value ?? (playerCarries.Value ? 1 : 0);
            return mode == 1 || (mode == 2 && rolls.Next(2) == 0);
        }

        private void RegisterSettings()
        {
            // Older installations may have both untouched 0.5.0 defaults in BepInEx.
            bool legacy = duration.Value == 3 && adultCycles.Value == 10;
            var oi = new FamilyOptions(legacy ? 10 : duration.Value, legacy ? 20 : adultCycles.Value,
                playerCarries.Value ? 1 : 0, spawnChance.Value);
            options = MachineConnector.SetRegisteredOI("rainworld.generations", oi) ? oi : null;
            Logger.LogInfo($"Remix registered={options != null}, pregnancy={PregnancyCycles}, growth={GrowthCycles}");
        }

        private sealed class FamilyOptions : OptionInterface
        {
            internal readonly Configurable<int> Pregnancy, Growth, Carrier, Encounter;
            internal readonly Configurable<bool>[] Carry = new Configurable<bool>[4], Sire = new Configurable<bool>[4];

            internal FamilyOptions(int pregnancy, int growth, int carrier, int encounter)
            {
                for (int i = 0; i < 4; i++)
                {
                    Carry[i] = config.Bind($"player{i+1}CanCarry", true);
                    Sire[i] = config.Bind($"player{i+1}CanImpregnate", true);
                }
                Carrier = config.Bind("pregnancyCarrier", carrier, new ConfigAcceptableRange<int>(0, 2));
                Encounter = config.Bind("wildEncounterPercent", Mathf.Clamp(encounter, 0, 100), new ConfigAcceptableRange<int>(0, 100));
                Pregnancy = config.Bind("pregnancyCycles", Mathf.Clamp(pregnancy, 1, 100), new ConfigAcceptableRange<int>(1, 100));
                Growth = config.Bind("growthCycles", Mathf.Clamp(growth, 1, 100), new ConfigAcceptableRange<int>(1, 100));
            }
            public override void Initialize()
            {
                base.Initialize();
                var lang = RWCustom.Custom.rainWorld.inGameTranslator.currentLanguage;
                bool zh = lang == InGameTranslator.LanguageID.Chinese || lang == InGameTranslator.LanguageID.TraditionalChinese;
                var tab = new OpTab(this, zh ? "家庭" : "Family");
                var players = new OpTab(this, zh ? "玩家" : "Players");
                Tabs = new[] { tab, players };
                players.AddItems(
                    new OpLabel(40, 530, zh ? "玩家能力" : "Player abilities", true),
                    new OpLabel(40, 470, zh ? "两项可以同时勾选，也可以都不选。仅对下次受孕生效。" : "Choose either, both or neither. Changes apply to future pregnancies.", false),
                    new OpLabel(230, 416, zh ? "可以受孕" : "Can carry", false),
                    new OpLabel(370, 416, zh ? "可以让同伴受孕" : "Can impregnate", false),
                    new OpLabel(40, 110, zh ? "玩家之间按上表配对。与 NPC 配对时还要符合家庭页设置。" : "For NPC partners, the Family tab also determines who can carry.", false),
                    new OpLabel(40, 65, zh ? "游戏内按 G 查看或关闭家谱。" : "Press G in game to show or hide the family tree.", false));
                for (int i = 0; i < 4; i++)
                {
                    float y = 355 - 58 * i;
                    players.AddItems(new OpLabel(40, y, PlayerName(i + 1), false),
                        new OpCheckBox(Carry[i], 255, y - 3), new OpCheckBox(Sire[i], 410, y - 3));
                }
                var group = new OpRadioButtonGroup(Carrier);
                tab.AddItems(group,
                    new OpLabel(45, 295, zh ? "野外相遇概率（每区域每周期，%）" : "Wild encounter per region per cycle (%)", false),
                    new OpUpdown(Encounter, new Vector2(410, 291), 120),
                    new OpLabel(45, 218, zh ? "与 NPC 配对时的受孕方" : "Who carries with an NPC partner?", false),
                    new OpLabel(80, 163, zh ? "同伴" : "Companion", false),
                    new OpLabel(250, 163, zh ? "主控蛞蝓猫" : "Player", false),
                    new OpLabel(415, 163, zh ? "随机（各 50%）" : "Either (50/50)", false),
                    new OpLabel(45, 525, "Generations", true),
                    new OpLabel(45, 440, zh ? "妊娠周期（下次受孕生效）" : "Pregnancy cycles (next pregnancy)", false),
                    new OpUpdown(Pregnancy, new Vector2(410, 436), 120),
                    new OpLabel(45, 365, zh ? "幼崽成年周期" : "Cycles to adulthood", false),
                    new OpUpdown(Growth, new Vector2(410, 361), 120),
                    new OpLabel(45, 75, zh ? "按成功冬眠次数计算，范围 1–100。成年后不会变回幼崽。" :
                        "1–100 successful sleeps. Adults stay adults.", false));
                group.SetButtons(new[] { new OpRadioButton(45, 160), new OpRadioButton(215, 160), new OpRadioButton(380, 160) });
            }
        }
    }
}
