# InFalsusExtension

------

**当前模组版本：1.0.0-rc2**

**制作和导入 1.0.0 扩展谱面请使用随候选配套的 [SPCConverter NEW](https://github.com/CrystLRK/SPCConverter)。**

------

InFalsusExtension 是 In Falsus 的一个模组，包含了包括但不限于加载自制谱面、自动游玩、扩展语句等一系列功能。

**使用前请备份存档数据；如有模组相关问题，请附上游戏版本、模组版本及对应日志进行反馈。**

## 主要功能

- 加载自制谱面及自制曲包；

  - 支持自定义背景图片 / 视频。
  - 支持自定义难度角标文本。

- 自动游玩，包括轮椅模式及自动游玩模式；

  - 提供 Ground-Only / Sky-Only 选项，开启时只会自动判定地面 / 天空 Note。
  - 默认情况下，只要开启任何形式的自动游玩模式，该次游玩**将不会记录成绩**。

- 练习模式，支持调整区间、倍速、镜像、保持流速和循环练习。
- 本地回放，支持拖动定位、调整倍速和与练习模式共用预设。
- 跳过剧情。展开剧情右上角菜单，点击退出与隐藏界面之间的「跳过剧情」并确认，即可跳过当前段落的对话、动画和视频。未读剧情也可跳过。
  - 全屏剧情视频播放时，可通过右上角的小箭头展开跳过按钮。
  - 遇到剧情选择或需要游玩的部分时停止跳过。剧情进度、奖励和解锁由游戏处理。

- 新增了对以下自定义语句的支持：

  - `bomb(timems, width, lane)`
  - `tap_f(time_ms, width, center, denominator)`
  - `bomb_f(time_ms, width, center, denominator)`
  - `hold_f(time_ms, center, width, denominator, duration_ms)`

  - `trackmove(time_ms, x, y, z, angle_xoz, angle_yoz, angle_xoy, ease, duration_ms)`

  - ```
    timinggroup(id, [noinput=true | noclip=true, noshadow=true, ignoremirror=true, anglex(), angley()]) {
    	...
    }
    ```

    - 也支持 In Falsus Studio+ 的 

      ```
      timinggroup(id):
      	...
      groupend()
      ```

      形式。

  - `showtext(time_ms, id, [size])`

  - `setcolor(time_ms, group, #RRGGBB[AA], edgeGlow=0, glow=1, skyarea)`

  - `scenecontrol(time_ms, params[params...])`

    - `scenecontrol(time_ms, trackdisplay, duration_ms, alpha)`
    - `scenecontrol(time_ms, huddisplay, duration_ms, alpha[, target])`
    - `scenecontrol(time_ms, hidegroup, groupId, flag)`
    - `scenecontrol(time_ms, alpha, groupId, duration_ms, alphaByte)`
    - `scenecontrol(time_ms, screen, source.effect, params..., transition_ms)`
      - 支持公共效果及来源命名的专属效果；参数和图片清单详见 [SCREEN 作者手册](docs/SYNTAX_SCREEN.md)。
    - 在谱头写入 `#config ONLY_ANOMALY=true` 后，`screen` 和 `huddisplay` 仅在异象重演时生效。
    
  - `audiooffset(offset_ms)`
  
  - `line(time_ms, start_x, start_y, start_x_den, start_y_den, end_x, end_y, end_x_den, end_y_den, ease, duration_ms, groupId)`

  - `skynote(time_ms, center_num, denominator, width_num)`

  - `bombarea(time_ms, start_center_num, start_den, start_width_num, end_center_num, end_den, end_width_num, left_ease, right_ease, duration_ms, groupId)`
  
  - 以上语句的具体使用方法及语义请查看 [扩展谱面语句总览](docs/SYNTAX.md)。
  
- 在显示设置中新增了独占全屏模式选项。

## 配置项

配置文件位于对应加载器的配置目录中：

- `EnableNegativeSpeedModify`：是否启用负流速 SkyArea / Hold 的视觉修正，默认 `true`；
- `HideNoInputBrackets`：是否隐藏 NoInput / NoClip SkyArea 的方括号，默认 `false`。首次升级到本版或后续版本时，两种加载器各自重置此项一次，之后保留手动选择。时长不足 2 ms 的 NoInput / NoClip 天空区不显示本体、投影和方括号。
- 同一种免判模式下，每个时间组内的同一作者组只有首条天空区有资格显示方括号。首条过短、在轨外、被隐藏、接在另一段末尾或被练习选段裁掉时，后面的条带不会补上方括号。
- `EnableCustomRating` 控制自制谱评级，默认 `false`，修改后重启游戏生效。
- `AutoplaySaveScores`：自动游玩时是否保存成绩，默认 `false`。

## 使用要求

- 截止目前模组正式版本 **1.0.0**，模组支持 Steam 正式版 **1.0.5**，**1.0.7b**。**1.5** 适配验证中。
- 游戏本体需要已安装 MelonLoader 0.7.x **或** BepInEx 6 IL2CPP 模组加载器。
- 需在 Release 内获取**符合当前加载器**的模组文件。

## 安装及更新

### MelonLoader

1. 完全退出游戏；

2. 完整解压 MelonLoader 版发行包，将其中的 `Mods/` 和附带资源目录放入**游戏根目录**；

3. 安装后游戏目录结构应如下所示：

```text
In Falsus/
  Mods/
    InFalsusChartExt.dll
  InFalsusChartExt/
    ...
```

4. 启动游戏。

### BepInEx

#### Steam 1.5 加载器更新（测试中）

游戏 1.5 使用 Unity 6000.6 和元数据 108。原版 BepInEx 6 IL2CPP x64 be.793 自带的生成器最高支持 106。只换模组 DLL 或 Profile 无法解决启动错误。

1. 完全退出游戏。已有 be.793 的用户先备份游戏目录里的 `BepInEx/core`，新安装请先准备 be.793 IL2CPP x64。
2. 把配套更新包 `BepInEx-IF150` 内的 `BepInEx` 文件夹解压到游戏根目录，确认合并并覆盖。请保留整套组件，不要混入旧版 DLL。更新包不含玩家配置、曲库或插件。
3. 按下文安装对应的模组和 Profile。首次启动请等待自动生成完成。检查 `BepInEx/LogOutput.log` 中的插件加载记录和 Profile 命中信息。回退时退出游戏，将整个 core 换回备份，旧组件仍无法读取 1.5。

此更新包由项目本地构建，基于 [be.793 源码](https://github.com/BepInEx/BepInEx/tree/dbc82f05b8ea34833de5b6a723eb60dd8398e0b1)，只将宿主传入运行库的版本参数改为 UnityInfo.Version 原值。配套 [Il2CppInterop 1.6.0-ci.1191](https://github.com/BepInEx/Il2CppInterop/tree/0d422e3339dc68af78ed8c34361f551bf91717b7)、Cpp2IL 2022.1.0-development.1772 及依赖。该组合未经 BepInEx 官方发布。使用旧版游戏或 MelonLoader 时跳过本节。

本轮验证范围为 BepInEx 下的曲库、进谱、游玩和重试。日志应出现 `latest-150`。同一份 BepInEx 模组 DLL 会按游戏和元数据的哈希选取对应模板，1.0.5 和 1.0.7b 继续使用各自的旧版 Profile。1.5 暂未开放新版设置和加载页的扩展控件、剧情跳过及未验证的练习和回放入口。依赖旧渲染管线或旧素材包的 `screen` 效果会跳过并提示，原谱和音符保留。MelonLoader 的 1.5 验证将在 BepInEx 通过后进行。

#### 安装模组

1. 完全退出游戏；

2. 完整解压 BepInEx 版发行包，将其中的 `BepInEx/` 和附带资源目录放入**游戏根目录**；

3. 安装后游戏目录结构应如下所示：

   ```text
   In Falsus/
     BepInEx/
       plugins/
         InFalsusChartExt.dll
     InFalsusChartExt/
       ...
   ```

4. 启动游戏。

如无特殊说明，两种版本的模组更新方法均为直接覆盖旧模组文件。
更新前请完全退出游戏，并保留已有配置文件和成绩文件；不要只更新 DLL。


## 导入自制谱

建议使用 [SPCConverter](https://github.com/CrystLRK/SPCConverter) 项目一键导入In Falsus Studio 工程或 Falsum 歌曲包。

导入后需**重启游戏**或在设置中手动点击**重载自制谱**才可以正常游玩导入的自制谱面。

明文谱面（SPC V0）需先用 SPCConverter 转换为 SPC V1。生成后请勿手动修改 `.spc` 文件名，否则游戏可能无法读取。

歌曲 `if` 顶层可写 `"copyright": "© 2026 Example Records"`。选曲页大卡片右下角显示该行，各难度共用。请自行填写 © 等符号。省略或填入非字符串时不显示，原版也会隐藏长度不足两个 UTF-16 代码单元的文本。

## 自制 B30

在加载器配置的 `[InFalsusChartExt]` 下将 `EnableCustomRating` 改为 `true`，重启游戏后在设置的「本地回放」旁打开「自制 B30」。无需安装 InFalsusRating。

- 只收录开启后完整打到结算的自制谱手打成绩。未通关但打完全曲也计入。提前失败、中退、重开前的对局、练习、回放、Auto 和 ENGINE 都不计入。关闭回放录制不影响评级。
- 在 SPCConverter NEW 的「难度」页填写定数。歌曲 `if` 也可写 `"constant": [null, null, null, 12.5]`，依次对应 MIN、EVO、ULT、FBD。定数须为正数，最多一位小数。留空仍可游玩，不从等级或角标推算。
- 同一谱面分别保留最高分、最高 Pace 和最高 Clear。总评取单曲评级最高的 30 项加权平均，第 1 名权重为 4，第 2 至 6 名为 2，其余为 1。不足 30 项按实际入选项计算。定数由谱师填写，排名仅供个人参考。
- 仅修改定数后，重载自制谱即可按新定数重算。替换谱面内容不会继承旧谱评级。备份时请保留 `InFalsusChartExt/custom-rating-v1.json`。
- 关闭开关会隐藏榜单、停止计算和记录，保留已有评级成绩。再次开启不补录历史成绩或关闭期间的对局。

## 练习模式

- 在设置中开启练习模式，或在正常游玩的暂停菜单中点击「练习」。
- 拖动红色游标 A 和蓝色游标 B 选择区间，白色游标用于预览。松手后保持暂停，点击「从 A 开始」重新游玩所选区间。
- 练习中按 `Esc` 暂停。选择「继续原局」可返回暂停时刻，保留本轮判定和分数。开启循环后，每轮从 A 重新计分。
- 「保持流速」可在调整倍速时维持音符移动速度。练习内的镜像设置不改变普通游玩的镜像设置。
- 在「预设」中保存区间和倍速。选择「重置谱面」可恢复整曲范围。
- 练习成绩不会保存。需要正常结算时，在练习菜单中选择「正常游玩」重新开始。

## 本地回放

- 默认开启「自动保存本地回放」。支持录制的玩家局自然完成后，回放文件保存在游戏目录的 `InFalsusChartExt/Replays/` 下。
- 在设置中打开「本地回放」选择记录。也可以在结算页按住左 `Shift` 再点击「重试」观看本局回放。如果结算前已经按住左 `Shift`，请先松开再按。
- 点击画面右侧的按钮展开进度条。空格键切换播放与暂停，拖动定位后点击「播放」继续。回放结束时停在末尾，点击「退出回放」返回结算页。

## 自定义立绘与字体

- 启动游戏时，模组会将缺少的原版静态立绘导出到 `InFalsusChartExt/portraits/`。直接编辑同名 PNG，建议保留原尺寸和透明背景，最高支持 4096 × 4096。删除对应 PNG 后重新启动即可恢复原图。
- 可将备用字体放在 `InFalsusChartExt/resources/fonts/font.otf`。游戏原字体缺字时才尝试替换，备用字体需能显示整段文字。仍有缺字时会尝试本机已安装的字体。

## 歌曲配置中的难度外观

歌曲目录的 if 可写 difficulty_style。数组依次对应 MIN、EVO、ULT、FBD。每槽用 null 沿用原样，也可单独设置 name、short_name、color。name 与 short_name 接受单行文本或使用 sc、tc、en、ja、ko 的多语对象。color 使用 #RRGGBB，适用于该谱档的难度主题装饰，保留原界面透明度动画。自制档同时设置 `short_name` 和 `color` 时，选曲页右上角各交互状态的难度短名使用主题浅色。歌曲卡片左上角梯形内的等级数字也按各自档位的主题色计算浅色。省略的字段沿用游戏原值。

~~~json
{
  "difficulty_style": [
    null, null, null,
    {"name": {"en": "INSCRIBED", "sc": "铭刻"}, "short_name": "INS", "color": "#CE747F"}
  ]
}
~~~

选曲和曲包逐曲卡显示缩写，成绩页显示全名。显示字段不参与谱面难度索引、解锁或计分。

## 注意事项

1. **使用本模组时，请不要使用其他类型的歌曲加载相关 Mod。**如果加载多个效果相同的 Mod，极易引发错误并导致游戏崩溃，**如果加载了功能不冲突的其他 Mod 并仍然导致游戏崩溃，请禁用本 Mod 并带着日志提交 Issue。**
   - 日志位置：
     - MelonLoader：`./MelonLoader/Logs`下**修改时间最晚的**`.log`文件。
     - BepInEx：`./BepInEx/LogOutput.log`
2. 本模组的 BepInEx 版已确认兼容  [InFalsusPerfPatch](https://github.com/Nanagokyuu/InFalsusPerfPatch) 与 [InFalsusRating](https://github.com/ATres001/InFalsusRating) ，可同时加载并推荐加载以上 Mod。

## 许可证

本项目使用 **GNU General Public License v3.0（GPL-3.0）**。

## 第三方与致谢

Autoplay 的触发方式、成绩隔离和结果页提示设计参考了 [RD-InFalsus-Mod](https://github.com/REDDRAGON-HL/RD-InFalsus-Mod)。

Copyright (c) 2026 RedDragon
Licensed under the MIT License.

`.if` 特殊难度文字格式参考了 [INF_Special-Level](https://github.com/Collapsing2112/INF_Special-Level)。

某新增语句的语法与表现设计参考了 [InfStudio_LyricShake](https://github.com/Collapsing2112/InfStudio_LyricShake)。

