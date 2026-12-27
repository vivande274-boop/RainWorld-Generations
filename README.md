# Rain World: Generations

[中文](#中文) · [English](#english) · [构建 / Build](#build) · [更新日志 / Changelog](CHANGELOG.md)

**v0.6.3** · Rain World 1.11.8 · Windows / Steam · Downpour

**必需前置 / Required mod** · [Name Your Friends](https://steamcommunity.com/sharedfiles/filedetails/?id=3775963449)

![家谱实机截图，双亲与三只幼崽 / In-game family tree with two parents and three pups](docs/family-tree.png)

## 中文

在野外遇见成年蛞蝓猫，分享食物，和愿意跟随你的同伴一起躲雨。共同冬眠后，你们可能迎来幼崽。每只幼崽的体型略有不同，长大后也可能离开母亲，独自探索。

### 第一次游玩

1. 使用故事模式，启用 Downpour 的 **More Slugcats Expansion**，订阅并启用前置 [Name Your Friends](https://steamcommunity.com/sharedfiles/filedetails/?id=3775963449)。本版在雨世界 1.11.8 上测试。建议先备份存档，使用独立存档槽试玩。
2. 按下方[构建步骤](#build)编译并放置文件。GitHub 的 Download ZIP 是源码，无法直接作为 Mod 加载。
3. 启动游戏，在 **Remix** 中启用 **Generations**，应用更改并按提示重启。
4. 探索普通房间，尝试把对方能吃的食物交给它。只有接受并吃完才增加信任。同一份食物只计一次。

### 多人设置

- **Remix → Generations → 玩家** 可分别设置玩家 1–4 的「可以受孕」和「可以让同伴受孕」。默认两项都开，可单选或全关，只影响下次受孕。想指定玩家 4 受孕、玩家 2 成为另一位亲代，就只保留这两个对应的勾选。
- 同一庇护所成功冬眠的成年玩家优先配对，无需赠食。每晚从允许的组合中随机选一对，按默认 50% 判定一次。每个存档同时最多一胎。Jolly 没有合适的玩家组合时才考虑合格 NPC，受「家庭」页限制。新增野外相遇限单人。
- **Jolly / Steam 远程同乐** 共用一份游戏和设置。**Rain Meadow 故事模式（实验性）** 要求所有人启用相同版本的 Generations 和前置 Name Your Friends，保留 `rainmeadow.json`。仅主机判定玩家之间的配对，按主机设置，主机为玩家 1，其余按房间编号排列。最多四人，每端一只。建议保持加入顺序，局域网重连后编号可能变化。尚未完成真实双机验证。

### 家谱与命名

单人和多人均可按 **G** 开关家谱。上方为双亲，下方为子代，连线表示亲子关系。每页最多四只子代，按 **N** 翻页。未建立家庭时显示当前玩家和同房间的蛞蝓猫。

用 Name Your Friends 给猫命名，家谱优先读取名字，其次是 Jolly 自定义昵称。未命名显示 slugcat1、slugcat2 等。家庭记录建立后编号随存档保留。Name Your Friends 1.1.1 会过滤中文，建议用英文或数字。

### 默认规则

| 机制 | 效果 |
|---|---|
| 野外相遇 | 每区域每周期判定一次，概率 20%。区域内有 3 只存活成年 NPC 时停止新增。自然成年或迁入可以超过上限。 |
| 信任 | 每次有效赠食 +20，达到 60 后可以跟随。默认需要 3 份。 |
| 妊娠 | 符合条件的成年同伴和玩家在同一庇护所成功冬眠后，有 50% 概率受孕。默认由 NPC 妊娠。 |
| 食量 | 默认妊娠 10 个成功冬眠周期。冬眠需求和胃容量逐步增加，最终每只幼崽多需一格。NPC 缺粮时暂停推进。 |
| 成长 | 每胎 1–3 只，受家庭名额限制，默认家庭上限 6。幼崽逐渐长大，默认 20 次成功冬眠后成年。 |
| 独立 | 成年子代对双亲的正好感随成功冬眠衰减。石块命中会降低对投掷者的好感，亲密度不足时会停止跟随。 |

**伴侣资格**　不限成年蛞蝓猫角色。NPC 对玩家的原版长期和临时好感均高于 0.5，或赠食信任达到 60，即可参与判定。也接受其他 Mod 生成、可识别为成年蛞蝓猫的 NPC。

**亲缘限制**　幼崽不参与。成年后按存档中的身份查双方各自的父母、祖父母和曾祖父母。任一方是另一方三代内的直系祖先，或双方在此范围内有共同祖先，均不能繁育。改名不影响判断。无法推断旧档或其他 Mod 未记录的亲缘。

受孕后醒来时，右下角显示受孕方和对应提示，例如「玩家1的肚子似乎有点不一样」。

在 **Remix → Generations → 家庭** 调整妊娠和成年时长（1–100）、野外相遇概率（0–100%）及受孕方（同伴、主控蛞蝓猫、随机各 50%）。受孕方选项只用于玩家与 NPC 配对，玩家之间按「玩家」页的设置配对。妊娠设置从下一次受孕生效。已有幼崽保留年龄，成年个体不会退回幼年。

首次运行后，可关闭游戏并编辑游戏目录下的 `BepInEx/config/rainworld.generations.cfg`。在 `[Population]` 中修改 `RegionLimit`。已有 Remix 设置优先。把概率设为 0 可停止新增野外相遇，已有个体仍会保留。

**测试版注意事项**　单人模式下，F8 会在玩家附近生成调试个体并留下存档标记，正常游玩无需使用。F9 输出状态到 `BepInEx/LogOutput.log`。当前只记录一个家庭，体型渐变只影响显示。尚未全面验证联机、所有战役和其他修改幼崽或 AI 的 Mod。停用前请备份存档，移除文件不会自动清除存档中的个体。

## English

Meet adult slugcats in the wild, share food and find shelter together. A companion who trusts you may follow you through the rain. After enough successful sleeps, you can watch a litter of pups grow up and decide whether to stay close to their mother.

### Getting started

1. Use Story mode with Downpour’s **More Slugcats Expansion** and the required [Name Your Friends](https://steamcommunity.com/sharedfiles/filedetails/?id=3775963449) enabled. Tested on Rain World 1.11.8 for Windows. Back up your save and try a separate slot first.
2. Follow the [build steps](#build) below. GitHub’s Download ZIP contains source code and cannot be loaded directly as a mod.
3. Enable **Generations** in **Remix**, apply the changes and restart if prompted.
4. Explore ordinary rooms and offer food the adult can eat. Trust increases only when the recipient accepts and finishes the food. Each item counts once.

### Co-op settings

- In **Remix → Generations → Players**, set **Can carry** and **Can impregnate** independently for each of four slots. Both default to on. Select either, both or neither. Changes apply to future pregnancies.
- Adult players who successfully sleep in the same shelter take priority and need no gifts. One eligible pairing is chosen at random for a single roll (50% by default). Only one pregnancy can be active per save. In Jolly, eligible NPCs are considered only if no player pairing qualifies. The Family tab also applies to NPC pairings. New wild encounters are single-player only.
- **Jolly / Steam Remote Play Together** share one installation and settings. **Rain Meadow Story (experimental)** requires everyone to enable matching versions of Generations and Name Your Friends and keep `rainmeadow.json`. Only the host rolls for player pairs using host settings. The host is P1, followed by lobby ID order. Up to four players, one avatar per client. Keep join order consistent as LAN IDs may change on reconnect. Two-device testing is pending.

### Family tree and names

Press **G** in solo or co-op to see parents linked to their pups. Press **N** to cycle branches or groups of four offspring. Before the first pregnancy the panel shows players and nearby slugcats.

Names from Name Your Friends take priority over custom Jolly names. Unnamed cats use slugcat1, slugcat2 and so on. Numbers persist once a family is recorded. Name Your Friends 1.1.1 limits names to printable ASCII with some punctuation excluded.

### Defaults

| Mechanic | Behaviour |
|---|---|
| Encounters | One 20% roll per region per cycle. New encounters stop at 3 living adult NPCs. Migration and growth can take the population above the limit. |
| Trust | Each accepted and consumed gift adds 20. Following becomes possible at 60, usually after 3 gifts. |
| Pregnancy | An eligible adult companion and player have a 50% chance to conceive after a successful sleep in the same shelter. The NPC carries by default. |
| Food | Pregnancy lasts 10 successful sleeps. Food capacity and the hibernation requirement rise in steps, up to one extra pip per pup. An underfed NPC pauses pregnancy progress. |
| Growth | Litters have 1–3 pups, subject to a family limit of 6. Pups vary in size and grow gradually, reaching adulthood after 20 successful sleeps. |
| Independence | Adult offspring gradually lose positive affinity toward their parents after successful sleeps. Rock hits lower affinity toward the thrower. Low affinity ends following. |

**Eligible companions**　Adult slugcats of any class can qualify, including compatible NPCs from other mods. Both native affinity values (like and temporary like) must exceed 0.5, or gift trust must reach 60.

**Kinship**　Pups cannot breed. For adults, each side is traced back through parents, grandparents and great-grandparents. Direct ancestors and pairs sharing any ancestor within that range are excluded. Names do not affect eligibility. Only recorded relationships can be checked.

On waking after conception, the lower-right corner identifies the carrier and displays “Player 1's belly feels a little different.”

Open **Remix → Generations → Family** to adjust pregnancy and growth (1–100 cycles), wild encounters (0–100%) and who carries the next litter. Choose Companion, Player or Either (50/50). This choice applies to player–NPC pairs. For two players, use the Players tab. Pregnancy changes apply at the next conception. Existing pups keep their age and adults stay adults.

After first launch, close the game and edit `BepInEx/config/rainworld.generations.cfg` under the game folder. Adjust `RegionLimit` under `[Population]`. Saved Remix settings take precedence. Set the chance to 0 to stop new encounters while retaining existing NPCs.

**Testing notes**　In single-player mode, F8 spawns a debug adult near the player and leaves a save marker. Avoid it during normal play. F9 logs status to `BepInEx/LogOutput.log`. This build tracks one family and scales juvenile sprites visually. Multiplayer, all campaigns and other pup or AI mods have not been fully tested. Back up your save before disabling the mod. Removing the files does not remove saved creatures.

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
| `Generations/rainmeadow.json` | `RainWorld_Data/StreamingAssets/mods/generations/rainmeadow.json` |
| `Generations/modinfo.json` | `RainWorld_Data/StreamingAssets/mods/generations/modinfo.json` |
| `Generations/bin/Release/net472/Generations.dll` | `RainWorld_Data/StreamingAssets/mods/generations/plugins/Generations.dll` |

缺少引用时，请检查游戏目录中的 `RainWorld_Data/Managed`、`BepInEx/core` 和 `BepInEx/plugins/HOOKS-Assembly-CSharp.dll`。  
If references are missing, check those paths in your game installation. Game assemblies are not included in this repository.
