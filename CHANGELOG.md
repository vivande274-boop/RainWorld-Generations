# 更新日志 / Changelog

[返回说明 / Back to README](README.md)

## 0.6.3

**升级前请先启用 [Name Your Friends](https://steamcommunity.com/sharedfiles/filedetails/?id=3775963449)。** 该 Mod 从本版起为必需前置，联机时所有人都需要启用。

- 单人和多人按 **G** 查看图形家谱。原版头像按个体颜色显示，连线标明双亲和子代。按 **N** 翻页。
- 家谱读取 Name Your Friends 名字和 Jolly 昵称。未命名的成员显示为 `slugcat1`、`slugcat2` 等。Name Your Friends 1.1.1 会过滤中文名字。
- 成年子代可以和无近亲关系的玩家配对。系统按存档中的个体身份向上查三代，拦截直系及有共同祖先的配对。改名不影响判断，缺失的亲缘记录无法补推。

**Enable [Name Your Friends](https://steamcommunity.com/sharedfiles/filedetails/?id=3775963449) before upgrading.** It is now required for everyone, including all online players.

- Press **G** in solo or co-op to see a family tree with colour-matched Rain World portraits and lines linking parents to pups. Use **N** to turn pages.
- The tree reads names from Name Your Friends and Jolly. Unnamed members appear as `slugcat1`, `slugcat2`, and so on. Name Your Friends 1.1.1 filters out Chinese characters.
- Adult offspring can pair with unrelated players. Generations checks three generations of recorded ancestors on each side and excludes direct relatives and pairs with a shared ancestor in that range. Renaming a slugcat does not change its ancestry. Missing relationships cannot be inferred.

## 0.6.2

- 在 Remix 中分别设置四位玩家能否受孕、能否让同伴受孕。每位玩家可任选一项、全选或全关。通知使用 Jolly 玩家称呼。
- 增加 Jolly 玩家配对和家谱快捷键。Rain Meadow 故事模式由主机结算，仍属实验性支持，尚未完成双机验证。

- Configure each of four players independently in Remix. A player can carry, impregnate a partner, do both or do neither. Notifications use Jolly player names.
- Added Jolly player pairing and a family tree hotkey. Rain Meadow Story uses host-side checks. Support remains experimental pending a two-device test.

## 0.6.1

- 兼容更多成年蛞蝓猫同伴，包括其他 Mod 生成的兼容 NPC。原版好感或赠食信任达标即可参与判定。
- 新增中英文受孕通知、玩家与 NPC 配对的受孕方选择，以及野外相遇概率设置。

- Extended eligibility to adult companions across slugcat classes, including compatible NPCs from other mods. Either native affinity or gift trust can qualify a companion.
- Added pregnancy notices in Chinese and English, a carrier setting for player–NPC pairs and an adjustable wild encounter chance.

## 0.6.0

- 初版公开源码，包含野外相遇、赠食信任、妊娠、生产和幼崽成长。
- Initial public source with wild encounters, gift-based trust, pregnancy, birth and pup growth.
