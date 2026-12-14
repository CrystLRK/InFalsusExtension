# screen 子模式作者手册

> 本手册是screen参数与图片资源的统一入口。包含12个原曲来源的81个入口及10个common公共入口；入口数量不等于不重复视觉种类。旧名称和编号1–9均要求迁移。

原曲来源部分说明现有12个来源、81个 `scenecontrol(...,screen,...)` 调用入口。部分入口复用相同算法或属于参数变体，81不表示81种互不重复的视觉效果。所有示例都是可插入源谱的语句片段；时间由作者安排。数值通常沿用配套测试谱的探测值，不代表官方推荐范围。只有 `tokonagi.monochrome=0.8` 单独查证过官方演出端点。

## 1. 基本语法与每个位置的含义

```text
scenecontrol(时间毫秒,screen,来源.效果,效果参数1,...,过渡毫秒)
scenecontrol(时间毫秒,screen,stop,来源.效果)
scenecontrol(时间毫秒,screen,clear,0)
```

例如：

```text
scenecontrol(10000,screen,tokonagi.monochrome,0.8,0)
scenecontrol(12000,screen,stop,tokonagi.monochrome)
```

| 位置 | 示例内容 | 含义 |
| --- | --- | --- |
| 第1项 | `10000` | 谱面逻辑时间，单位毫秒，即第10秒；不是点击开始后的墙钟时间 |
| 第2项 | `screen` | 选择 screen 演出分支 |
| 第3项 | `tokonagi.monochrome` | 来源前缀＋子模式；不同来源的同名效果不能互换 |
| 中间效果参数 | `0.8` | 单色目标参数；有多个参数时必须按各模式表中的顺序全部填写 |
| 最后一项 | `0` | 过渡时间，单位毫秒；0表示立即到达目标值 |

上例第10秒开启单色，第12秒立即停止。**最后的0不是“持续0毫秒”；设置后会保持，直到修改、stop、clear或退出。** 一参数模式总共5项、二参数模式6项、三参数模式7项、四参数模式8项。

`stop` 只关闭指定子模式，且立即执行，不带强度或淡出时长；`clear,0` 立即清除本谱所有新 screen 效果。背景及其它兼容效果是否继续，取决于它们自己的活动状态。

### 自制谱异象重演

在明文 SPC 的 chart(...) 之前添加以下谱头指令：

~~~
#config ONLY_ANOMALY=true
chart(120, 4)
~~~

开启游戏里的异象重演开关时，本谱的 SCREEN 指令照常执行。重演关闭时，本谱的 SCREEN 指令不执行。省略该谱头或写 false，SCREEN 按普通谱面事件执行。同一谱头只声明一次。

歌曲目录中的 if 可以通过 anomaly 选择重演片头。一个相对 MP4 路径供四个难度共用；也可写四槽数组，依次对应 MIN、EVO、ULT、FBD。null 槽没有片头。

~~~json
{"anomaly": [null, null, "anomaly/ult.mp4", "anomaly/fbd.mp4"]}
~~~

视频缺失、读取或解码失败，或玩家跳过时，游戏继续进入谱面。重演开关开启时，受 ONLY_ANOMALY 控制的 SCREEN 仍按谱面时钟执行。

## 2. 渐变、淡出与多参数写法

### 从零渐变到目标，再淡出并真正停止

```text
scenecontrol(10000,screen,tokonagi.monochrome,0.8,500)
scenecontrol(12000,screen,tokonagi.monochrome,0,300)
scenecontrol(12300,screen,stop,tokonagi.monochrome)
```

第10秒开始用500ms从当前值变化到0.8；若此前未激活，该模式从零值起步。第12秒用300ms回到零；第12.3秒再stop解除模式。过渡使用 smoothstep：起止平缓，中段较快，不是线性变化，也不是官方原曲复合曲线。活动中再次写同一模式，从该事件时刻的当前参数续接。**把参数写成0并不会停用关键词或释放其背景占用；需要停止时仍写stop。** 多参数模式的所有参数共用末尾这一个过渡时间。

### Latent Duality 背景模糊：两个参数

```text
scenecontrol(10000,screen,latentduality.blur,0.35,0.35,0)
scenecontrol(12000,screen,stop,latentduality.blur)
```

第一个0.35对应 `_BlurCell`（模糊单元参数），第二个对应 `_BlurDistort`（模糊扭曲参数），最后0仍然是过渡毫秒。它不是只接受一个“模糊强度”的旧 `blur`。

### Kuukaku 纵向损坏：效果量和位置分量

```text
scenecontrol(10000,screen,kuukaku.vertical_corruption,0.35,0.5,0.5,0)
scenecontrol(12000,screen,stop,kuukaku.vertical_corruption)
```

依次是损坏效果量、位置x、位置y、过渡毫秒。位置是原着色器的输入；尚未确认其坐标单位，不能把(0.5,0.5)解释成已保证的屏幕中心或像素位置。

### Tactom Chug：四分量必须全部填写

```text
scenecontrol(10000,screen,tactom.chug,0.25,0.2,0.15,0.1,0)
scenecontrol(12000,screen,stop,tactom.chug)
```

四个效果参数依次写入 `_ChugAmount.x/y/z/w`，末尾才是过渡毫秒。四分量各自对应哪项独立视觉特征尚未确认，不将它们擅自命名为强度、频率、速度或颜色。

### Tokonagi Chaos：效果量、相位、冲击

```text
scenecontrol(10000,screen,tokonagi.chaos,0.35,0.5,0.35,0)
scenecontrol(12000,screen,stop,tokonagi.chaos)
```

依次写入 `_ChaosAmount`、`_ChaosPhase`、`_ChaosKick`；三个值必须同时提供。它们不是三层效果，也不包含尾部过渡时间。

## 3. 组合、互斥和背景切换

### 可以组合：Scanline 与 Crash

```text
scenecontrol(10000,screen,latentduality.scanline,0.35,0)
scenecontrol(10000,screen,latentduality.crash,0.35,0)
scenecontrol(12000,screen,stop,latentduality.scanline)
scenecontrol(14000,screen,clear,0)
```

第10秒开启两个兼容子模式；第12秒只停止扫描线，Crash仍活动；第14秒清除全部本谱screen。这个组合不等于重放整首原曲的剧情调度。

### 互斥：Scanline 与 Glitch

```text
scenecontrol(10000,screen,latentduality.scanline,0.35,0)
scenecontrol(11000,screen,latentduality.glitch,0.35,0)
scenecontrol(12000,screen,stop,latentduality.glitch)
scenecontrol(13000,screen,latentduality.scanline,0.35,0)
scenecontrol(15000,screen,clear,0)
```

第11秒Glitch替换Scanline。第12秒停止Glitch后，先前被替换的Scanline不会自动恢复，因此第13秒需要重新写一次。相同谱面时刻按源谱语句先后应用，后写的互斥模式生效；互斥不是两种效果交叉淡化。

### 不同来源的背景效果材质会切换

```text
scenecontrol(10000,screen,tokonagi.monochrome,0.8,0)
scenecontrol(11000,screen,latentduality.network,0.5,0)
scenecontrol(13000,screen,tokonagi.monochrome,0.8,0)
scenecontrol(15000,screen,clear,0)
```

第11秒Latent背景来源替换Tokonagi背景，第13秒显式切回。这个示例切换的是效果材质，两个模式仍以当前谱面底图为基础，不是自动换成对应原曲曲绘。三项图片适配与第二图清单见本手册第9节。不同来源背景不同时叠加；停用新背景不会自动恢复已被替换的旧背景。

### 不同来源的后处理保留激活次序

```text
scenecontrol(10000,screen,enigma.crash,0.35,0)
scenecontrol(10000,screen,tokonagi.crash,0.35,0)
scenecontrol(12000,screen,clear,0)
```

此例依次激活Enigma和Tokonagi后处理；交换语句顺序不保证画面相同。同一活动子模式只更新参数，不重置自己的激活次序。同来源兼容后处理共享材质流程，不按每个参数新增一层独立后处理。

CodeLeviathan和Zetta的Crash同时带背景联动，作为一个单元开启/停用；后续背景来源切换也会停止该联动单元，不能当成纯后处理强行保留半套。

## 4. 官方参数转为本项目语句的示例

已确认官方Tokonagi演出使用过单色端点0.8，对应本项目唯一效果参数 `_Monochrome`：

```text
scenecontrol(10000,screen,tokonagi.monochrome,0.8,0)
scenecontrol(12000,screen,stop,tokonagi.monochrome)
```

其中0.8来自已查证的官方参数；10000、12000和stop由作者安排。原官方片段还经过复合曲线，因此这只转换“单色端点设置”，不声称是官方原曲的准确时刻、完整持续段或等价曲线。其它示例数值均为作者探测值。

## 5. 全部81个调用入口：参数顺序与可复制示例

下面每行都是**独立示例**：统一在第10秒立即设置。不要把所有行同时贴到一个时刻测试，否则背景与互斥模式会按规则替换。要显示2秒，可在第12秒写该模式的stop；要清空全部，可写 `scenecontrol(12000,screen,clear,0)`。

“p1/p2/...”仅表示参数位置，实际语句只填数字，不填写p1等文字。表中的原生属性名用于准确对应参数；并不意味着已有统一物理单位或取值范围。

### chronophobia

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `chronophobia.cell` | 背景 | p1 → `_CellAmount`：单元图案控制量 | `scenecontrol(10000,screen,chronophobia.cell,0.35,0)` | 无 |
| `chronophobia.rush` | 背景 | p1 → `_RushAmount`：Rush 推进效果量 | `scenecontrol(10000,screen,chronophobia.rush,0.35,0)` | 无 |
| `chronophobia.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,chronophobia.crash,0.35,0)` | 无 |

### codeleviathan

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `codeleviathan.aura` | 背景 | p1 → `_AuraAmount`：光晕控制量 | `scenecontrol(10000,screen,codeleviathan.aura,0.35,0)` | 无 |
| `codeleviathan.hmove` | 背景 | p1 → `_HMoveAmount`：横向移动控制量；p2 → `_HMoveSeed`：横向移动种子输入，不是强度 | `scenecontrol(10000,screen,codeleviathan.hmove,0.35,42,0)` | 无 |
| `codeleviathan.block_glitch` | 后处理 | p1 → `_BlockGlitchAmount`：块状故障控制量 | `scenecontrol(10000,screen,codeleviathan.block_glitch,0.35,0)` | 无 |
| `codeleviathan.crash` | 后处理＋背景联动 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,codeleviathan.crash,0.35,0)` | 无 |

### coldsea

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `coldsea.ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,coldsea.ephemeral,0.35,0)` | 无 |
| `coldsea.first_transition` | 背景 | p1 → `_FirstTransitionPhase`：首次转场相位 | `scenecontrol(10000,screen,coldsea.first_transition,0.5,0)` | `coldsea.red`、`coldsea.tri_displace` |
| `coldsea.hnoise` | 背景 | p1 → `_Hnoise`：横向噪声控制量 | `scenecontrol(10000,screen,coldsea.hnoise,0.35,0)` | 无 |
| `coldsea.impact` | 背景 | p1 → `_ImpactAmount`：冲击效果量 | `scenecontrol(10000,screen,coldsea.impact,0.35,0)` | 无 |
| `coldsea.red` | 背景 | p1 → `_RedAmount`：红色着色控制量 | `scenecontrol(10000,screen,coldsea.red,0.35,0)` | `coldsea.first_transition`、`coldsea.tri_displace` |
| `coldsea.tri_displace` | 背景 | p1 → `_TriDisplaceAmount`：三角图案位移量 | `scenecontrol(10000,screen,coldsea.tri_displace,0.35,0)` | `coldsea.first_transition`、`coldsea.red` |
| `coldsea.chroma_zoom` | 后处理 | p1 → `_ChromaZoomAmount`：色差缩放控制量 | `scenecontrol(10000,screen,coldsea.chroma_zoom,0.35,0)` | 无 |
| `coldsea.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,coldsea.crash,0.35,0)` | 无 |
| `coldsea.drop_kick` | 后处理 | p1 → `_DropKickAmount`：Drop Kick 冲击控制量 | `scenecontrol(10000,screen,coldsea.drop_kick,0.35,0)` | `coldsea.glitch` |
| `coldsea.glitch` | 后处理 | p1 → `_GlitchAmount`：对应来源的故障效果量 | `scenecontrol(10000,screen,coldsea.glitch,0.35,0)` | `coldsea.drop_kick` |
| `coldsea.warp` | 后处理 | p1 → `_WarpAmount`：扭曲控制量 | `scenecontrol(10000,screen,coldsea.warp,0.35,0)` | 无 |

### enigma

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `enigma.hnoise` | 背景 | p1 → `_Hnoise`：横向噪声控制量 | `scenecontrol(10000,screen,enigma.hnoise,0.35,0)` | 无 |
| `enigma.impact` | 背景 | p1 → `_ImpactAmount`：冲击效果量 | `scenecontrol(10000,screen,enigma.impact,0.35,0)` | 无 |
| `enigma.ripple` | 背景 | p1 → `_RippleAmount`：波纹效果量；p2 → `_RippleBeat`：波纹节拍输入 | `scenecontrol(10000,screen,enigma.ripple,0.35,1,0)` | `enigma.tri_displace` |
| `enigma.rush` | 背景 | p1 → `_RushAmount`：Rush 推进效果量 | `scenecontrol(10000,screen,enigma.rush,0.35,0)` | 无 |
| `enigma.tri_displace` | 背景 | p1 → `_TriDisplaceAmount`：三角图案位移量 | `scenecontrol(10000,screen,enigma.tri_displace,0.35,0)` | `enigma.ripple` |
| `enigma.block_glitch` | 后处理 | p1 → `_BlockGlitchAmount`：块状故障控制量 | `scenecontrol(10000,screen,enigma.block_glitch,0.35,0)` | 无 |
| `enigma.chroma_zoom` | 后处理 | p1 → `_ChromaZoomAmount`：色差缩放控制量 | `scenecontrol(10000,screen,enigma.chroma_zoom,0.35,0)` | 无 |
| `enigma.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,enigma.crash,0.35,0)` | 无 |

### kiretsu

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `kiretsu.asanoha_displace` | 背景 | p1 → `_AsanohaDisplaceAmount`：麻叶图案位移量 | `scenecontrol(10000,screen,kiretsu.asanoha_displace,0.35,0)` | 无 |
| `kiretsu.egasumi_displace` | 背景 | p1 → `_EgasumiDisplaceAmount`：绘霞图案位移量 | `scenecontrol(10000,screen,kiretsu.egasumi_displace,0.35,0)` | `kiretsu.kikkou_displace`、`kiretsu.seigaiha_displace`、`kiretsu.shippou_displace`、`kiretsu.uroko_displace`、`kiretsu.yagasuri_displace` |
| `kiretsu.ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,kiretsu.ephemeral,0.35,0)` | 无 |
| `kiretsu.impact` | 背景 | p1 → `_ImpactAmount`：冲击效果量 | `scenecontrol(10000,screen,kiretsu.impact,0.35,0)` | 无 |
| `kiretsu.kikkou_displace` | 背景 | p1 → `_KikkouDisplaceAmount`：龟甲图案位移量 | `scenecontrol(10000,screen,kiretsu.kikkou_displace,0.35,0)` | `kiretsu.egasumi_displace`、`kiretsu.seigaiha_displace`、`kiretsu.shippou_displace`、`kiretsu.uroko_displace`、`kiretsu.yagasuri_displace` |
| `kiretsu.seigaiha_displace` | 背景 | p1 → `_SeigaihaDisplaceAmount`：青海波图案位移量 | `scenecontrol(10000,screen,kiretsu.seigaiha_displace,0.35,0)` | `kiretsu.egasumi_displace`、`kiretsu.kikkou_displace`、`kiretsu.shippou_displace`、`kiretsu.uroko_displace`、`kiretsu.yagasuri_displace` |
| `kiretsu.shippou_displace` | 背景 | p1 → `_ShippouDisplaceAmount`：七宝图案位移量 | `scenecontrol(10000,screen,kiretsu.shippou_displace,0.35,0)` | `kiretsu.egasumi_displace`、`kiretsu.kikkou_displace`、`kiretsu.seigaiha_displace`、`kiretsu.uroko_displace`、`kiretsu.yagasuri_displace` |
| `kiretsu.uroko_displace` | 背景 | p1 → `_UrokoDisplaceAmount`：鳞图案位移量 | `scenecontrol(10000,screen,kiretsu.uroko_displace,0.35,0)` | `kiretsu.egasumi_displace`、`kiretsu.kikkou_displace`、`kiretsu.seigaiha_displace`、`kiretsu.shippou_displace`、`kiretsu.yagasuri_displace` |
| `kiretsu.yagasuri_displace` | 背景 | p1 → `_YagasuriDisplaceAmount`：矢羽图案位移量 | `scenecontrol(10000,screen,kiretsu.yagasuri_displace,0.35,0)` | `kiretsu.egasumi_displace`、`kiretsu.kikkou_displace`、`kiretsu.seigaiha_displace`、`kiretsu.shippou_displace`、`kiretsu.uroko_displace` |
| `kiretsu.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,kiretsu.crash,0.35,0)` | 无 |
| `kiretsu.malfunction` | 后处理 | p1 → `_MalfunctionAmount`：故障演出控制量 | `scenecontrol(10000,screen,kiretsu.malfunction,0.35,0)` | 无 |

### kuukaku

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `kuukaku.ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,kuukaku.ephemeral,0.35,0)` | 无 |
| `kuukaku.impact` | 背景 | p1 → `_ImpactAmount`：冲击效果量 | `scenecontrol(10000,screen,kuukaku.impact,0.35,0)` | 无 |
| `kuukaku.vertical_corruption` | 背景 | p1 → `_VerticalCorruptionAmount`：纵向损坏效果量；p2 → `_VerticalCorruptionPosition.x`：损坏位置输入；p3 → `_VerticalCorruptionPosition.y`：损坏位置输入 | `scenecontrol(10000,screen,kuukaku.vertical_corruption,0.35,0.5,0.5,0)` | 无 |
| `kuukaku.red` | 背景 | p1 → `_RedAmount`：红色着色控制量 | `scenecontrol(10000,screen,kuukaku.red,0.35,0)` | 无 |
| `kuukaku.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,kuukaku.crash,0.35,0)` | 无 |
| `kuukaku.glitch` | 后处理 | p1 → `_GlitchAmount`：对应来源的故障效果量 | `scenecontrol(10000,screen,kuukaku.glitch,0.35,0)` | 无 |

### latentduality

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `latentduality.blur` | 背景（当前谱图，无需第二图） | p1 → `_BlurCell`：背景模糊的单元参数；p2 → `_BlurDistort`：背景模糊的扭曲参数 | `scenecontrol(10000,screen,latentduality.blur,0.35,0.35,0)` | `latentduality.hacker_transition`、`latentduality.network` |
| `latentduality.hacker_transition` | 背景（需转场目标图清单） | p1 → `_HackerTransitionAmount`：Hacker 转场控制量 | `scenecontrol(10000,screen,latentduality.hacker_transition,0.35,0)` | `latentduality.blur`、`latentduality.network` |
| `latentduality.network` | 背景 | p1 → `_NetworkPhase`：网络图案相位输入 | `scenecontrol(10000,screen,latentduality.network,0.5,0)` | `latentduality.blur`、`latentduality.hacker_transition` |
| `latentduality.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,latentduality.crash,0.35,0)` | 无 |
| `latentduality.glitch` | 后处理 | p1 → `_BlurGlitch`：Latent Duality 故障参数 | `scenecontrol(10000,screen,latentduality.glitch,0.35,0)` | `latentduality.scanline` |
| `latentduality.scanline` | 后处理 | p1 → `_ScanlineAmount`：扫描线效果量 | `scenecontrol(10000,screen,latentduality.scanline,0.35,0)` | `latentduality.glitch` |

### memoire

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `memoire.ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,memoire.ephemeral,0.35,0)` | 无 |
| `memoire.ripple` | 背景 | p1 → `_RipplePhase`：波纹相位输入 | `scenecontrol(10000,screen,memoire.ripple,0.5,0)` | 无 |
| `memoire.bright` | 背景（需亮态图清单） | p1 → `_BrightAmount`：亮态状态控制量（BrightMap由清单提供） | `scenecontrol(10000,screen,memoire.bright,0.35,0)` | 无 |
| `memoire.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,memoire.crash,0.35,0)` | 无 |

### phylaxron

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `phylaxron.chroma_zoom` | 背景 | p1 → `_ChromaZoomAmount`：色差缩放控制量 | `scenecontrol(10000,screen,phylaxron.chroma_zoom,0.35,0)` | `phylaxron.feedback`、`phylaxron.slash_displace`、`phylaxron.static_noise` |
| `phylaxron.ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,phylaxron.ephemeral,0.35,0)` | 无 |
| `phylaxron.feedback` | 背景 | p1 → `_FeedbackAmount`：Feedback 效果量；p2 → `_FeedbackRotation`：Feedback 旋转输入，不能默认当作角度 | `scenecontrol(10000,screen,phylaxron.feedback,0.35,0.35,0)` | `phylaxron.chroma_zoom`、`phylaxron.slash_displace`、`phylaxron.static_noise` |
| `phylaxron.slash_displace` | 背景 | p1 → `_SlashDisplaceAmount`：斩线位移量 | `scenecontrol(10000,screen,phylaxron.slash_displace,0.35,0)` | `phylaxron.chroma_zoom`、`phylaxron.feedback`、`phylaxron.static_noise` |
| `phylaxron.static_noise` | 背景 | p1 → `_StaticNoiseAmount`：静态噪声控制量 | `scenecontrol(10000,screen,phylaxron.static_noise,0.35,0)` | `phylaxron.chroma_zoom`、`phylaxron.feedback`、`phylaxron.slash_displace` |
| `phylaxron.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,phylaxron.crash,0.35,0)` | 无 |
| `phylaxron.glitch` | 后处理 | p1 → `_GlitchAmount`：对应来源的故障效果量 | `scenecontrol(10000,screen,phylaxron.glitch,0.35,0)` | 无 |

### tactom

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `tactom.alt_color` | 背景 | p1 → `_AltColorAmount`：备用颜色混合控制量 | `scenecontrol(10000,screen,tactom.alt_color,0.35,0)` | 无 |
| `tactom.chug` | 背景 | p1 → `_ChugAmount.x`：Chug 四分量向量，四个参数必须同时填写；p2 → `_ChugAmount.y`：Chug 四分量向量，四个参数必须同时填写；p3 → `_ChugAmount.z`：Chug 四分量向量，四个参数必须同时填写；p4 → `_ChugAmount.w`：Chug 四分量向量，四个参数必须同时填写 | `scenecontrol(10000,screen,tactom.chug,0.25,0.2,0.15,0.1,0)` | 无 |
| `tactom.hnoise` | 背景 | p1 → `_Hnoise`：横向噪声控制量 | `scenecontrol(10000,screen,tactom.hnoise,0.35,0)` | 无 |
| `tactom.rush` | 背景 | p1 → `_RushAmount`：Rush 推进效果量 | `scenecontrol(10000,screen,tactom.rush,0.35,0)` | 无 |
| `tactom.block_glitch` | 后处理 | p1 → `_BlockGlitchAmount`：块状故障控制量 | `scenecontrol(10000,screen,tactom.block_glitch,0.35,0)` | 无 |
| `tactom.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,tactom.crash,0.35,0)` | 无 |

### tokonagi

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `tokonagi.enter_effect` | 背景 | p1 → `_EnterEffectZOffset`：入场效果 Z 偏移输入 | `scenecontrol(10000,screen,tokonagi.enter_effect,0.35,0)` | `tokonagi.neuro` |
| `tokonagi.bg_ephemeral` | 背景 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,tokonagi.bg_ephemeral,0.35,0)` | 无 |
| `tokonagi.neuro` | 背景 | p1 → `_NeuroAmount`：神经图案控制量 | `scenecontrol(10000,screen,tokonagi.neuro,0.35,0)` | `tokonagi.enter_effect` |
| `tokonagi.tri_displace` | 背景 | p1 → `_TriDisplaceAmount`：三角图案位移量 | `scenecontrol(10000,screen,tokonagi.tri_displace,0.35,0)` | 无 |
| `tokonagi.monochrome` | 背景 | p1 → `_Monochrome`：单色控制量 | `scenecontrol(10000,screen,tokonagi.monochrome,0.8,0)` | 无 |
| `tokonagi.chaos` | 后处理 | p1 → `_ChaosAmount`：Chaos 效果量；p2 → `_ChaosPhase`：Chaos 相位输入；p3 → `_ChaosKick`：Chaos 冲击输入 | `scenecontrol(10000,screen,tokonagi.chaos,0.35,0.5,0.35,0)` | 无 |
| `tokonagi.crash` | 后处理 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,tokonagi.crash,0.35,0)` | 无 |
| `tokonagi.pp_ephemeral` | 后处理 | p1 → `_EphemeralAmount`：Ephemeral 瞬态效果量 | `scenecontrol(10000,screen,tokonagi.pp_ephemeral,0.35,0)` | 无 |
| `tokonagi.glitch` | 后处理 | p1 → `_GlitchAmount`：对应来源的故障效果量 | `scenecontrol(10000,screen,tokonagi.glitch,0.35,0)` | `tokonagi.hnoise` |
| `tokonagi.hnoise` | 后处理 | p1 → `_HnoiseAmount`：横向噪声效果量 | `scenecontrol(10000,screen,tokonagi.hnoise,0.35,0)` | `tokonagi.glitch` |
| `tokonagi.warp_zoom` | 后处理 | p1 → `_WarpZoomAmount`：扭曲缩放控制量 | `scenecontrol(10000,screen,tokonagi.warp_zoom,0.35,0)` | 无 |

### zetta

| 子模式 | 输出层 | 参数顺序与含义 | 第10秒立即设置的示例 | 同来源互斥模式 |
| --- | --- | --- | --- | --- |
| `zetta.cell` | 背景 | p1 → `_CellAmount`：单元图案控制量 | `scenecontrol(10000,screen,zetta.cell,0.35,0)` | 无 |
| `zetta.rush` | 背景 | p1 → `_RushAmount`：Rush 推进效果量 | `scenecontrol(10000,screen,zetta.rush,0.35,0)` | 无 |
| `zetta.chroma_zoom` | 后处理 | p1 → `_ChromaZoomAmount`：色差缩放控制量 | `scenecontrol(10000,screen,zetta.chroma_zoom,0.35,0)` | 无 |
| `zetta.crash` | 后处理＋背景联动 | p1 → `_CrashAmount`：Crash 崩坏效果量 | `scenecontrol(10000,screen,zetta.crash,0.35,0)` | 无 |

## 6. 参数范围与使用限制

### 当前谱图与第二图

背景模式默认处理当前谱面底图，不会自动切成来源歌曲的原图。三种特殊图片输入如下：

| 模式 | 实际图片与注意事项 |
| --- | --- |
| `latentduality.blur` | `_SpecialMap`绑定当前谱图，不需要第二张图 |
| `latentduality.hacker_transition` | 当前谱图为起点，`secondImage`为转场目标图，参数控制转场进度 |
| `memoire.bright` | 当前谱图为主图，`secondImage`为亮态图；不是任意图片的纯曝光增亮 |

第二图与Custom颗粒经可编辑清单提供，缺失或解码失败只停用依赖模式并提示，不回退到原曲图片。本机原版噪声/图案等素材仍按各模式依赖引用，不等于原曲完整背景图片。

### 重复模式与暗角

`chronophobia.crash`与`memoire.crash`在相同参数和输入下为严格重复；其它相似模式可能有内嵌常量、纹理、参数位置或背景联动差异，不能按同名直接改写前缀。两个相同处理同时开启仍会叠加，当前未做运行去重。

四角变黑的名称是**暗角（Vignette）**。原版有公共 `_VignetteColor` 输入，81来源入口未另加该通道；本轮新增common.vignette及颜色/中心/形状入口，提供独立可编辑暗角。旧 `vignette` 名称/编号6仍是禁用迁移项，不要当作现可用语句。

### 参数单位与其它限制

| 参数类型 | 已确认的含义 | 使用注意 |
| --- | --- | --- |
| Amount、Monochrome等效果量 | 对应表中原着色器控制参数 | 没有统一0–1限制；示例0.35不代表上限、推荐强度或保证最明显的值 |
| Phase等相位 | 指定该效果的相位输入，可用后续语句改变 | 不把相位值直接当秒数；单条语句不自动生成原曲的相位时间轴 |
| HMoveSeed | 横移模式的种子输入 | 例值42不是强度；现有语法按浮点输入处理，不额外宣称必须是整数 |
| RippleBeat | Enigma Ripple的节拍相关输入 | 例值1不代表已确认的1 BPM，具体单位尚未确定 |
| FeedbackRotation | Feedback旋转输入 | 不假定为角度或弧度，例值不附加单位 |
| VerticalCorruptionPosition.x/y | 原效果的二维位置输入 | 不假定为像素坐标或标准化屏幕坐标 |
| EnterEffectZOffset | Tokonagi入场效果的Z偏移输入 | 尚未确认物理单位，不称为米或直接相机距离 |
| Chug.x/y/z/w | 四分量向量的固定书写顺序 | 所有分量同时填写，具体独立视觉含义未确认 |

- 全部效果参数必须为有限数，最终按float32存储；不能无损写入现有SPC分数字段的值会明确报错。过渡时间不能为负，参数数量必须完整，不能省略末尾过渡时间。
- 背景默认意图是使用当前谱面底图；三项图片槽的配置见本手册第9节，不再用原曲图片兜底。原版专用噪声、单元、网络等图案仍来自本机安装素材，与完整背景图片的角色不同。缺少已确认底图时，背景及背景联动单元不输出，不冒用其它原曲底图。
- 同名效果必须带来源前缀。比如 `enigma.ripple` 接收效果量与节拍输入，而 `memoire.ripple` 只接收相位；二者不是参数可互换的同一模式。
- Kiretsu的Egasumi、Kikkou、Seigaiha、Shippou、Uroko、Yagasuri互斥，Asanoha可独立叠加；各来源其它互斥关系以表中具体子模式名为准。
- Tokonagi的 `bg_ephemeral` 与 `pp_ephemeral` 属于不同层。Kuukaku的Mute尚未开放，不能以近似语句代替；原版卡牌、判定和玩法回调也不属于screen参数。
- 本分支只设置指定子模式，不自动补全整首原版演出的其它动作、判定条件或复杂曲线。素材只引用匹配版本的本机原版资源，不要求从原曲时间线先挑战一遍，也不导出或再分发原版素材。
- 暂停跟随谱面逻辑时间；向后跳转重建状态；重试、切谱、退出清理本谱效果。语句示例通过转换不等于已证明每项参数的全部可见范围或所有GPU组合表现。

## 7. 旧screen模式迁移

旧名称及编号1–9已弃用：`blur`、`crt`、`chromatic`、`glass`、`analogglitch`、`vignette`、`filmgrain`、`coloradjust`、`bloom`。转谱会明确报错，要求作者按新效果重新选择；没有自动等价替换。

旧 `blur` 不能直接改名后沿用原参数；例如新 `latentduality.blur` 是背景模式，需要模糊单元和扭曲两个参数。其它同名模式也应逐项查看本表，不能把旧编号解释为新效果。

## 8. 各来源保留的纹理依赖

| 来源 | 背景材质纹理属性 | 后处理材质纹理属性 |
|---|---|---|
| `chronophobia` | _BaseMap, _BlueNoiseMap, _CellMap | _BlueNoiseMap |
| `codeleviathan` | _BaseMap, _BlueNoiseMap | _BlueNoiseMap |
| `coldsea` | _BaseMap, _BlueNoiseMap | _BlueNoiseMap |
| `enigma` | _BaseMap, _BlueNoiseMap | _BlueNoiseMap |
| `kiretsu` | _BaseMap, _BlueNoiseMap | _BlueNoiseMap |
| `kuukaku` | _BaseMap, _BlueNoiseMap, _VerticalFBMMap | _BlueNoiseMap |
| `latentduality` | _BaseMap, _BlueNoiseMap, _CellMap, _NetworkMap, _SpecialMap | _BlueNoiseMap |
| `memoire` | _BaseMap, _BlueNoiseMap, _BrightMap | _BlueNoiseMap |
| `phylaxron` | _BaseMap, _BlueNoiseMap, _StaticNoiseMap | _BlueNoiseMap |
| `tactom` | _BaseMap, _BlueNoiseMap, _DisplaceCellMap | _BlueNoiseMap |
| `tokonagi` | _BaseMap, _BlueNoiseMap | _BlueNoiseMap |
| `zetta` | _BaseMap, _BlueNoiseMap, _CellMap | _BlueNoiseMap |

## 9. 公共效果与可编辑图片清单

10个common入口归为4组：暗角4项、胶片颗粒2项、调色2项、Bloom2项。

### 语法、参数与默认值

```text
scenecontrol(时间毫秒,screen,模式,参数...,过渡毫秒)
scenecontrol(时间毫秒,screen,stop,模式)
scenecontrol(时间毫秒,screen,clear,0)
```

| 入口 | 参数顺序 | 范围 / 默认 |
| --- | --- | --- |
| common.vignette | 强度、边缘柔和度 | 0–1、0.01–1 / 0、0.2 |
| common.vignette_color | 红、绿、蓝 | 各0–1 / 0、0、0 |
| common.vignette_center | 中心x、中心y | 各0–1 / 0.5、0.5 |
| common.vignette_shape | 圆形开关 | 0或1 / 0 |
| common.filmgrain | 强度、亮部抑噪响应 | 各0–1 / 0、0.8 |
| common.filmgrain_type | 颗粒类型 | 整数0–10 / 0 |
| common.coloradjust | 曝光、对比、色相、饱和度 | 有限EV值、-100–100、-180–180度、-100–100 / 均0 |
| common.coloradjust_filter | 红、绿、蓝滤色 | 各0–1 / 1、1、1 |
| common.bloom | 强度、亮度阈值、散射、亮度上限 | 非负、非负、0–1、非负 / 0、0.9、0.7、65472 |
| common.bloom_tint | 红、绿、蓝染色 | 各0–1 / 1、1、1 |

所有值沿float32边界校验，不静默夹取。圆形/类型是离散项，必须填整数且过渡为0；其它项使用smoothstep过渡。暗角颜色不另接alpha：强度由主项控制。暗角颜色沿原生直接RGB输入，调色滤色/Bloom染色沿各自原生步骤线性化；不需作者预先转换gamma。

颗粒类型：0 Thin1、1 Thin2、2–7 Medium1–6、8 Large01、9 Large02、10 Custom。响应越大，亮部颗粒越弱；Custom要求清单提供纹理，中性噪声值为0.5。

Bloom首版为Gaussian、半分辨率起步、最多6级；不含dirt或其它滤波算法。阈值是gamma空间亮度阈值，散射控制光晕半径。曝光以EV表示：+1约增亮一档，-1约减暗一档。Bloom和调色的组合遵循固定公共管线，不能把四组随意穿插到其它来源材质之间。

### 配置、启用与停止

四个主项是common.vignette、common.filmgrain、common.coloradjust、common.bloom。颜色/中心/形状/类型等附属项只改配置，单独写不会启动效果；先配置再写主项即可。

- 主项stop：立即关闭本组，并把本组附属配置恢复默认值。
- 附属项stop：只把该配置恢复默认，不关闭主项。
- clear,0：立即清本谱全部screen及公共配置。
- 活动中再次设置从当时的当前值续接；重试/回退重放源事件，不残留上一遍配置。
- 公共四组构成一个合成块；第一组启用时取得该块的激活次序，全部主项停止后释放该次序。与原曲来源后处理按块激活次序组合。
- 新公共暗角提供可编辑形状，不宣称与某首原曲的固定暗角逐像素一致。去重不属于本轮。

### 可直接使用的作者示例

以下时刻与强度为作者安排，不是官方原曲时间轴。

```text
scenecontrol(10000,screen,common.vignette_color,0.8,0.1,0.1,0)
scenecontrol(10000,screen,common.vignette_center,0.3,0.5,0)
scenecontrol(10000,screen,common.vignette_shape,1,0)
scenecontrol(10000,screen,common.vignette,0.55,0.3,500)
scenecontrol(14000,screen,stop,common.vignette)
scenecontrol(16000,screen,common.filmgrain_type,8,0)
scenecontrol(16000,screen,common.filmgrain,0.4,0.8,300)
scenecontrol(20000,screen,common.coloradjust_filter,0.7,1,0.4,0)
scenecontrol(20000,screen,common.coloradjust,0.3,25,25,-40,300)
scenecontrol(24000,screen,common.bloom_tint,1,0.3,0.15,0)
scenecontrol(24000,screen,common.bloom,1.2,0.35,0.7,65472,300)
scenecontrol(28000,screen,clear,0)
```

官方Tokonagi单色端点0.8仍可写为：
```text
scenecontrol(10000,screen,tokonagi.monochrome,0.8,0)
```
这里仅0.8有原版参数证据，10000ms仍为作者时间；不能据此推导原曲准确起止或完整曲线。

### 可编辑图片清单

源谱是`demo.spc`时，旁边放`demo.screen.json`：

```json
{
  "schema": "ifce.screen-resources.1",
  "images": {
    "bright": { "path": "images/bright.png" },
    "target": { "path": "images/target.png" },
    "grain": { "path": "images/grain.png" }
  },
  "effects": {
    "memoire.bright": { "secondImage": "bright" },
    "latentduality.hacker_transition": { "secondImage": "target" },
    "common.filmgrain": { "grainTexture": "grain" }
  }
}
```

- Bright：当前谱图为主图，清单图片为亮态图。
- Hacker Transition：当前谱图转向清单目标图。
- Latent Blur：自动用当前谱图作为SpecialMap，不要求第二图。
- FilmGrain类型10：使用清单grainTexture；类型0–9使用本机原版颗粒预设。
- 图片必须为曲包内相对PNG/JPEG路径；资源ID只用字母数字、下划线、短横线。拒绝重复/未知键、绝对路径、..越界和链接。
- 单图最大4096×4096、文件32MiB；本谱最多32图，编码字节与解码RGBA各最多128MiB。不同槽引用同一ID只创建一份纹理。
- 转换器会把图片复制到输出谱名对应的.screen-assets目录并改写输出清单；源清单不改。重命名源谱、目标谱或跨目录复制时，通过最新打包器处理，不只复制SPC。
- 每个模式每谱一个第二图，本轮没有时间轴中途切换资源ID的语法。需要不同转场目标时须拆成不同谱或等待后续语法。
- 缺图、坏图或加载未完成时不绘制依赖它的效果；失败提示模式与原因，其它效果和歌曲继续，禁止改用原曲图。修改清单后重新载入谱重试。
- HDR显示输出、XR及非2D目标尚未验收，公共块会停用并提示，原版画面继续。

### 公共块输出能力边界

公共块沿当前相机原生alpha能力与同帧FastSRGB选项准备自有材质。当前兼容性表绑定游戏1.0.7及其本机资源、Direct3D11后端；不支持的输出组合会局部停用common并提示，保留普通画面与原81来源。入口与参数不因此变化。公共效果、Custom颗粒和第二图已完成本轮用户验收；不支持的后端/输出组合仍按上述边界处理。

## 10. 效果验收、兼容性和示例边界

本轮正式测试已确认公共效果、Bloom、Custom颗粒、Bright/Hacker第二图及返回重进。文档中的91个入口来自当前契约，含不同行为/参数变体；不声称每个入口的所有参数组合都已逐项实机覆盖。

所有示例时刻由作者安排。仅Tokonagi单色端点0.8有独立官方参数证据；不可据此把任意示例当官方完整时间轴。未确认单位继续标为未知，不伪造物理意义或推荐上限。来源素材要求本机匹配版本，图片支持PNG/JPEG；本轮正式包的图片验收使用PNG，JPEG像素不在该实机包覆盖内。

通用失败提示会指出缺图、解码失败、资源/版本或渲染条件问题。正常游玩不应出现排障采样保存提示；探针退出不会停用实际效果，也不会改变参数。
