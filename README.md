# Rain World: Generations

[中文](#中文) · [English](#english) · **v0.6.0** · Windows / Steam · Downpour

## 中文

在野外遇见成年蛞蝓猫，分享食物，和愿意跟随你的同伴一起躲雨。共同冬眠后，你们可能迎来幼崽。每只幼崽的体型略有不同，长大后也可能离开母亲，独自探索。

### 第一次游玩

1. 使用单人故事模式，启用 Downpour 的 **More Slugcats Expansion**。本版在雨世界 1.11.8 上测试。建议先备份存档，使用独立存档槽试玩。
2. 按下方[构建步骤](#build)编译并放置文件。GitHub 的 Download ZIP 是源码，无法直接作为 Mod 加载。
3. 启动游戏，在 **Remix** 中启用 **Generations**，应用更改并按提示重启。
4. 探索普通房间，尝试把对方能吃的食物交给它。只有接受并吃完才增加信任。同一份食物只计一次。

### 默认规则

| 机制 | 效果 |
|---|---|
| 野外相遇 | 每区域每周期判定一次，概率 20%。区域内有 3 只存活成年 NPC 时停止新增。自然成年或迁入可以超过上限。 |
| 信任 | 每次有效赠食 +20，达到 60 后可以跟随。默认需要 3 份。 |
| 妊娠 | 符合条件的成年同伴和玩家在同一庇护所成功冬眠后，有 50% 概率受孕。默认由 NPC 妊娠。 |
| 食量 | 默认妊娠 10 个成功冬眠周期。冬眠需求和胃容量逐步增加，最终每只幼崽多需一格。NPC 缺粮时暂停推进。 |
| 成长 | 每胎 1–3 只，受家庭名额限制，默认家庭上限 6。幼崽逐渐长大，默认 20 次成功冬眠后成年。 |
| 独立 | 成年子代对双亲的正好感随成功冬眠衰减。石块命中会降低对投掷者的好感，亲密度不足时会停止跟随。 |

在 **Remix → Generations → 家庭** 调整妊娠和成年时长，范围 1–100。妊娠设置从下一次受孕生效。已有幼崽保留年龄，成年个体不会退回幼年。

首次运行后，可关闭游戏并编辑游戏目录下的 `BepInEx/config/rainworld.generations.cfg`。在 `[Population]` 中修改 `ChancePercent` 和 `RegionLimit`。把概率设为 0 可停止新增野外相遇，已有个体仍会保留。

**测试版注意事项**　F8 会在玩家附近生成调试个体并留下存档标记，正常游玩无需使用。F9 输出状态到 `BepInEx/LogOutput.log`。当前只记录一个家庭，体型渐变只影响显示。尚未全面验证联机、所有战役和其他修改幼崽或 AI 的 Mod。停用前请备份存档，移除文件不会自动清除存档中的个体。

## English

Meet adult slugcats in the wild, share food and find shelter together. A companion who trusts you may follow you through the rain. After enough successful sleeps, you can watch a litter of pups grow up and decide whether to stay close to their mother.

### Getting started

1. Use single-player Story mode with Downpour’s **More Slugcats Expansion** enabled. Tested on Rain World 1.11.8 for Windows. Back up your save and try a separate slot first.
2. Follow the [build steps](#build) below. GitHub’s Download ZIP contains source code and cannot be loaded directly as a mod.
3. Enable **Generations** in **Remix**, apply the changes and restart if prompted.
4. Explore ordinary rooms and offer food the adult can eat. Trust increases only when the recipient accepts and finishes the food. Each item counts once.

### Defaults

| Mechanic | Behaviour |
|---|---|
| Encounters | One 20% roll per region per cycle. New encounters stop at 3 living adult NPCs. Migration and growth can take the population above the limit. |
| Trust | Each accepted and consumed gift adds 20. Following becomes possible at 60, usually after 3 gifts. |
| Pregnancy | An eligible adult companion and player have a 50% chance to conceive after a successful sleep in the same shelter. The NPC carries by default. |
| Food | Pregnancy lasts 10 successful sleeps. Food capacity and the hibernation requirement rise in steps, up to one extra pip per pup. An underfed NPC pauses pregnancy progress. |
| Growth | Litters have 1–3 pups, subject to a family limit of 6. Pups vary in size and grow gradually, reaching adulthood after 20 successful sleeps. |
| Independence | Adult offspring gradually lose positive affinity toward their parents after successful sleeps. Rock hits lower affinity toward the thrower. Low affinity ends following. |

Set pregnancy and growth to 1–100 cycles in **Remix → Generations → Family**. Pregnancy changes apply at the next conception. Existing pups keep their age and adults stay adults.

After first launch, close the game and edit `BepInEx/config/rainworld.generations.cfg` under the game folder. Adjust `ChancePercent` and `RegionLimit` under `[Population]`. Set the chance to 0 to stop new encounters while retaining existing NPCs.

**Testing notes**　F8 spawns a debug adult near the player and leaves a save marker. Avoid it during normal play. F9 logs status to `BepInEx/LogOutput.log`. This build tracks one family and scales juvenile sprites visually. Multiplayer, all campaigns and other pup or AI mods have not been fully tested. Back up your save before disabling the mod. Removing the files does not remove saved creatures.

## Build

需要 .NET SDK、.NET Framework 4.7.2 目标包和本地游戏程序集。从仓库根目录运行 PowerShell，按实际情况修改游戏路径。  
Install the .NET SDK and .NET Framework 4.7.2 targeting pack. Run PowerShell from the repository root and point `$game` at your own game installation.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Rain World'
dotnet build .\Generations\Generations.csproj -c Release "-p:GameDir=$game"
```

关闭游戏，将下列文件放进游戏目录。先备份已有版本，避免与创意工坊订阅版重复加载。  
Close the game and copy the files below into your game directory. Back up any existing version and avoid loading both a local copy and a Workshop subscription.

| 源文件 / Source | 游戏目录下的目标 / Destination relative to Rain World |
|---|---|
| `Generations/modinfo.json` | `RainWorld_Data/StreamingAssets/mods/generations/modinfo.json` |
| `Generations/bin/Release/net472/Generations.dll` | `RainWorld_Data/StreamingAssets/mods/generations/plugins/Generations.dll` |

缺少引用时，请检查游戏目录中的 `RainWorld_Data/Managed`、`BepInEx/core` 和 `BepInEx/plugins/HOOKS-Assembly-CSharp.dll`。  
If references are missing, check those paths in your game installation. Game assemblies are not included in this repository.

