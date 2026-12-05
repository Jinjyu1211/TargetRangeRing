# 自定义职业圈：Buff 生成条件

> 当前开发版已移除所有自动技能预设，旧预设条目迁移删除，手动配置保留。新增手动圆/扇/直线技能范围与目标身位提示，配置版本 16；当前说明见 [SKILL_SHAPES.md](SKILL_SHAPES.md)。下文预设相关内容仅为历史记录，不代表当前功能。

## 2026-12-04 客户端核验及一键预设

已通过 DalamudMCP 查询当前国服客户端，164 个内置状态 ID 全部存在。追加 22 组已核对技能、职业归属与基础距离的默认关闭预设，覆盖 12 个追加职业；用户勾选启用即可。完整映射、适用范围和证据见 [PRESETS.md](PRESETS.md)。原有自定义空条件圈仍默认隐藏。配置版本为 15，185 项隔离检查通过。下文为上一轮目录构建来源记录。


## 显示规则

每个自定义职业圈保存独立的 `RequiredBuffIds` 和 `RequireAllBuffs`。默认未选择 Buff，因此不显示；原配置迁移后同样需要选择条件。列表为空、包含未知/其他职业 ID、或本机 Status 表未收录该 ID 时均隐藏，不提供绕过条件的“始终显示”选项。

默认任一所选 Buff 存在即可显示；勾选“满足全部”后需同时存在。检测对象是本地玩家，不是圈所在目标；检测 Buff 存在，不限制施加者、层数或剩余秒数。每个圈的启用开关、有效目标、职业选择及通用总开关/战斗/副本条件仍需满足。通用“强制显示”只保留原有的战斗/副本条件例外，不能绕过 Buff 条件。玩家判定点和默认近战目标圈不受本功能影响。

条件失效时立即移除普通绘图或销毁 VFX；条件恢复时重新显示。状态不变时复用图形和样式，不每帧重新注册。状态列表查询使用实际 PR 1.5.11.1 的 `PromeRotation.Helpers.StatusHelper.HasStatus(IBattleChara, uint)`，已检查实现为扫描 `StatusList` 匹配 `StatusId`。名称在插件初始化时读取本机 `Lumina.Excel.Sheets.Status`，显示本地语言并保留数值 ID，游戏内不访问网络。

## 内置列表来源与范围

职业归属候选来自本地 WrathCombo PvE 对应职业的 Buff ID 定义（`Combos/PvE/<JOB>/*_Helper.cs`，青魔法师为 BLU.cs），仅提取数值事实，没有引入其实现代码或运行时依赖。PR 提供状态查询 API，不提供已核实的全职业 Buff ID 字典；不能把这份目录称为 PR 的完整内置目录。

所有保留 ID 的名称和正面状态分类经 XIVAPI v2 Status 表批量核对，2026-12-03 查询；排除了召唤师候选中的技能 ID 16517、赤魔法师候选中的失传连锁咏唱 2560 和青魔法师的负面状态 1727。法系/治疗组补充即刻咏唱 167、沉稳咏唱 160、醒梦 1204；物理远程组补充速行 1199。按职业提供列表，避免用户面对所有职业混在一起的 ID。

这是已核验的 PvE 职业/职能状态目录，不声称覆盖所有版本、PvP、特殊区域或未来追加状态。保留游戏数据中仍存在的历史状态，不保证当前职业循环必定会产生它们；本机表中没有的状态不会出现在可选列表中。配置使用稳定 ID，列表中同名状态以 ID 区分。Buff 名称可来自同职业给予队友的效果，是否满足仍以玩家自身实际持有为准。

数据版本：`a6763f1ad063eb10`；schema：`exdschema@2:rev:e773c41a90aed788cf4c1c48469fa85618ef01fb`。

查询入口：[XIVAPI Status](https://v2.xivapi.com/api/sheet/Status)。目录共 190 个职业/职能条目，164 个不同 ID。

## 按职业划分的内置 ID

以下为核验时的英文名称；游戏内优先显示本地语言。

### 白魔法师（Job ID 24）

Regen `158`、Medica II `150`、Medica III `3880`、Presence of Mind `157`、Thin Air `1217`、Divine Benison `1218`、Aquaveil `2708`、Sacred Sight `3879`、Liturgy of the Bell `2709`、Divine Grace `3881`、Temperance `1872`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 学者（Job ID 28）

Galvanize `297`、Sacred Soil `299`、Dissipation `791`、Emergency Tactics `792`、Excogitation `1220`、Recitation `1896`、Seraphic Veil `1917`、Catalyze `1918`、Impact Imminent `3882`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 占星术士（Job ID 33）

Aspected Benefic `835`、Aspected Helios `836`、Helios Conjunction `3894`、Intersection `1889`、Horoscope `1890`、Horoscope Helios `1891`、Neutral Sect `1892`、Suntouched `3895`、Neutral Sect `1921`、Divination `1878`、Lord of Crowns Drawn `2054`、Lady of Crowns Drawn `2055`、Giant Dominance `1248`、Clarifying Draw `2713`、Macrocosmos `2718`、Balance Drawn `913`、Bole Drawn `914`、Arrow Drawn `915`、Spear Drawn `916`、Ewer Drawn `917`、Spire Drawn `918`、The Balance `3887`、The Bole `3890`、The Arrow `3888`、The Spear `3889`、The Ewer `3891`、The Spire `3892`、Lightspeed `841`、Synastry `845`、Synastry `846`、Divining `3893`、Earthly Dominance `1224`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 贤者（Job ID 40）

Kardia `2604`、Kardion `2605`、Eukrasia `2606`、Eukrasian Diagnosis `2607`、Eukrasian Prognosis `2609`、Haima `2612`、Panhaima `2613`、Kerachole `2618`、Zoe `2611`、Holosakos `3365`、Eudaimonia `3899`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 吟游诗人（Job ID 23）

Raging Strikes `125`、Barrage `128`、Mage's Ballad `135`、Army's Paeon `137`、Battle Voice `141`、Nature's Minne `1202`、The Wanderer's Minuet `2216`、Troubadour `1934`、Blast Arrow Ready `2692`、Radiant Finale `2722`、Shadowbite Ready `3002`、Hawk's Eye `3861`、Resonant Arrow Ready `3862`、Radiant Encore Ready `3863`、Peloton `1199`。

### 机工士（Job ID 31）

Reassembled `851`、Tactician `1951`、Wildfire `1946`、Overheated `2688`、Flamethrower `1205`、Hypercharged `3864`、Excavator Ready `3865`、Full Metal Machinist `3866`、Peloton `1199`。

### 舞者（Job ID 38）

Flourishing Cascade `1814`、Flourishing Fountain `1815`、Flourishing Windmill `1816`、Flourishing Shower `1817`、Flourishing Fan Dance `2021`、Silken Symmetry `2693`、Silken Flow `2694`、Flourishing Finish `2698`、Flourishing Starfall `2700`、Flourishing Symmetry `3017`、Flourishing Flow `3018`、Standard Step `1818`、Technical Step `1819`、Standard Finish `1821`、Technical Finish `1822`、Threefold Fan Dance `1820`、Fourfold Fan Dance `2699`、Peloton `1199`、Closed Position `1823`、Dance Partner `1824`、Shield Samba `1826`、Last Dance Ready `3867`、Finishing Move Ready `3868`、Dance of the Dawn Ready `3869`、Devilment `1825`。

### 黑魔法师（Job ID 25）

Firestarter `165`、Ley Lines `737`、Circle of Power `738`、Triplecast `1211`、Astral Fire `173`、Astral Fire II `174`、Astral Fire III `175`、Umbral Ice `176`、Umbral Ice II `177`、Umbral Ice III `178`、Thunderhead `3870`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 召唤师（Job ID 27）

Further Ruin `2701`、Garuda's Favor `2725`、Titan's Favor `2853`、Ifrit's Favor `2724`、Searing Light `2703`、Ruby's Glimmer `3873`、Refulgent Lux `3874`、Crimson Strike Ready `4403`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 赤魔法师（Job ID 35）

Swiftcast `167`、Verfire Ready `1234`、Verstone Ready `1235`、Dualcast `1249`、Acceleration `1238`、Embolden `1239`、Embolden `1297`、Manafication `1971`、Magick Barrier `2707`、Magicked Swordplay `3875`、Thorned Flourish `3876`、Grand Impact Ready `3877`、Prefulgence Ready `3878`、Surecast `160`、Lucid Dreaming `1204`。

### 青魔法师（Job ID 36）

Waxing Nocturne `1718`、Boost `1716`、Phantom Flurry `2502`、Tingling `2492`、Harmonized `2118`、Aetheric Mimicry: Tank `2124`、Aetheric Mimicry: DPS `2125`、Basic Instinct `2498`、Winged Reprobation `3640`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

### 绘灵法师（Job ID 42）

Subtractive Palette `3674`、Aetherhues II `3676`、Rainbow Bright `3679`、Hammer Time `3680`、Monochrome Tones `3691`、Starry Muse `3685`、Tempera Coat `3686`、Hyperphantasia `3688`、Inspiration `3689`、Subtractive Spectrum `3690`、Starstruck `3681`、Swiftcast `167`、Surecast `160`、Lucid Dreaming `1204`。

## 验证

使用本机 PR 1.5.11.1 / Dalamud API 15 引用的 Release 构建与 117 项模拟宿主行为检查。检查覆盖新旧配置、条件为空、Buff 出现/失效、任一/全部匹配、检测自身而非目标、各圈缓存、跨职业/未知 ID、通用条件、三种后端、VFX 销毁重建和客户端缺少状态。VFX 使用模拟句柄验证生命周期，不等于原生函数已在游戏内验证。

```powershell
dotnet run --project tests/DrawerChecks.csproj -c Release
dotnet build TargetRangeRing.csproj -c Release -p:OutputPath=bin/Development/
```

建议游戏内以白魔法师为例：追加职业，在判定圈选择“神速咏唱 / Presence of Mind”ID 157；选中有效目标，在符合通用条件时验证 Buff 出现后显示、消失后隐藏。再增加醒梦 1204 验证“任一/全部”行为，最后检查禁用、战斗/副本限制和 VFX 后端。未执行游戏操作、未覆盖原插件目录、未推送或发布。
