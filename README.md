# InFalsusExtension

------

**当前模组版本：1.0.0**

**制作和导入 1.0.0 扩展谱面请使用[SPCConverter NEW 2.1.0](https://github.com/CrystLRK/SPCConverter/releases)。**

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
  

## 配置项

配置文件位于对应加载器的配置目录中：

- `EnableNegativeSpeedModify`：是否启用负流速 SkyArea / Hold 的视觉修正，默认 `true`。
- `HideNoInputBrackets`：是否隐藏 NoInput / NoClip SkyArea 的方括号，默认 `false`。
- `EnableCustomRating` 控制自制谱评级，默认 `false`，修改后重启游戏生效。
- `AutoplaySaveScores`：自动游玩时是否保存成绩，默认 `false`。

## 安装及更新

#### **Steam 版需要安装特殊版本模组加载器，其他渠道的旧版本请在对应官方发布渠道正常安装加载器。**
两种模组包都不含加载器。下文的游戏根目录是 `infalsus.exe` 所在的文件夹。

| Windows 游戏版本 | MelonLoader | BepInEx 6 IL2CPP x64 |
| --- | --- | --- |
| **1.5.0b（当前游戏版本）** | **0.7.4-ci.2708（version.dll）** | **特制版 be.999 v108** |
| 1.5 | 请更新游戏或使用 BepInEx 版 | 特制版 be.999 v108 |
| 1.0.7b、1.0.5 | 0.7.3 | be.793 |

### 第一次安装

1. 完全退出游戏。若已安装表中对应的加载器，直接跳到第 3 步。
2. 只安装所选的加载器。切换加载器时，先按原加载器的说明卸载，避免两个加载器同时启动。**MelonLoader 使用 `version.dll`，BepInEx be.999 v108 使用 `winhttp.dll`，请勿同时安装两种加载器。**
   - **MelonLoader**　从本项目 Release 下载 `MelonLoader-0.7.4-ci.2708-versiondll-win-x64.zip`，完整解压到游戏根目录。该包基于官方 CI 构建，仅将代理文件固定为 `version.dll`，其他文件保持原样。
   - **BepInEx**　游戏 1.5 和 1.5.0b 请使用[特制版 BepInEx be.999 v108](https://github.com/REDDRAGON-HL/InFalsus-BepInEx/releases/tag/v6.0.0-be.999-v108)，下载 `BepInEx-6.0.0-be.999-v108-win-x64.zip`。完整解压到游戏根目录，确认 `BepInEx/`、`dotnet/`、`doorstop_config.ini` 和 `winhttp.dll` 与 `infalsus.exe` 同级。旧版游戏可使用表中的常规 IL2CPP x64 包。
3. 从 [模组发布页](https://github.com/CrystLRK/InFalsusExtension/releases) 下载与加载器同名的 ZIP，将**全部内容**解压到游戏根目录。检查下面两处路径，避免多套一层文件夹。

   | 模组包 | 插件位置 | 共用资源目录 |
   | --- | --- | --- |
   | MelonLoader | `Mods/InFalsusChartExt.dll` | `InFalsusChartExt/` |
   | BepInEx | `BepInEx/plugins/InFalsusChartExt/InFalsusChartExt.dll` | `InFalsusChartExt/` |

4. 启动游戏。首次启动需要等待加载器生成文件。进入设置后，能看到「本地回放」和「重载自制谱」即表示扩展界面已加载。

### 从旧版更新

1. 完全退出游戏，备份自制曲库、加载器配置、成绩和回放。保留游戏根目录下已有的 `InFalsusChartExt/`、`Mods/`、`UserData/` 和 `MelonLoader/` 文件夹。
2. 按上表下载与游戏版本匹配的加载器包，完整解压到游戏根目录并覆盖同名文件。不要把新包解压到额外的子目录，也不要同时保留两套加载器入口。
   - 从 MelonLoader 0.7.3 更新到 1.5.0b 使用 `MelonLoader-0.7.4-ci.2708-versiondll-win-x64.zip`。新旧入口都使用 `version.dll`，完整解压并覆盖即可，不需要另行改名或移动 DLL。
   - BepInEx 更新同样完整覆盖对应包。BepInEx 仍使用 `winhttp.dll`，请只选择一种加载器。
3. 将对应的模组 ZIP 完整解压到游戏根目录并覆盖同名文件。若旧版 DLL 直接放在 `BepInEx/plugins/`，请移出旧 DLL，只保留上表所列的一份。个人配置、成绩和曲库文件不要删除。
4. 重启游戏并在设置中检查扩展入口。仅更新模组无需重新导入已有歌曲。

## 导入自制谱

建议使用 [SPCConverter](https://github.com/CrystLRK/SPCConverter) 项目一键导入In Falsus Studio 工程或 Falsum 歌曲包。

导入后需**重启游戏**或在设置中手动点击**重载自制谱**才可以正常游玩导入的自制谱面。

明文谱面（SPC V0）需先用 SPCConverter 转换为 SPC V1。生成后请勿手动修改 `.spc` 文件名，否则游戏可能无法读取。

歌曲 `if` 顶层可写 `"copyright": "© 2026 Example Records"`。选曲页大卡片右下角显示该行，各难度共用。请自行填写 © 等符号。省略或填入非字符串时不显示，原版也会隐藏长度不足两个 UTF-16 代码单元的文本。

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

## 注意事项

请勿同时启用多个歌曲加载模组。遇到崩溃时，先停用其他模组再试。如需提交 Issue，请附上游戏版本、加载器版本和本次启动的日志。

- MelonLoader 日志位于 `MelonLoader/Latest.log`。
- BepInEx 日志位于 `BepInEx/LogOutput.log`。

## 许可证

本项目使用 **GNU General Public License v3.0（GPL-3.0）**。

## 第三方与致谢

Autoplay 的触发方式、成绩隔离和结果页提示设计参考了 [RD-InFalsus-Mod](https://github.com/REDDRAGON-HL/RD-InFalsus-Mod)。

Copyright (c) 2026 RedDragon
Licensed under the MIT License.

`.if` 特殊难度文字格式参考了 [INF_Special-Level](https://github.com/Collapsing2112/INF_Special-Level)。

某新增语句的语法与表现设计参考了 [InfStudio_LyricShake](https://github.com/Collapsing2112/InfStudio_LyricShake)。

