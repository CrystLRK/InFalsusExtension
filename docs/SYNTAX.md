# InFalsusExtension 扩展谱面语句总览

> 适用版本：InFalsusExtension 1.0.0 开发候选

## 语句状态速查

| 语句                       | 当前状态 | 主要作用                                  |
| -------------------------- | -------- | ----------------------------------------- |
| `tap_f`、`hold_f`、`bomb_f` | 支持 | 地面自由定位，按实际重叠轨判定 |
| `bomb(...)`                | 支持     | 独立视觉、独立判定的地雷音符              |
| `timinggroup(...) { ... }` | 推荐写法 | 独立视觉流速；可附加 `noinput` / `noclip`、`noshadow`、`ignoremirror` |
| `trackmove(...)`           | 支持     | 移动、旋转或回正游戏轨道                  |
| `showtext(...)`            | 支持     | 按谱面时间显示文本                        |
| `setcolor(...)`            | 支持     | 修改指定 SkyArea 或 Line 组的配色    |
| `line(...)`                | 支持     | 不判定、不计分的装饰线                    |
| `scenecontrol(...)`        | 支持     | 控制轨道、HUD 和时间组的呈现，触发 SCREEN 效果 |
| `audiooffset(...)`         | 支持     | 调整 gameplay 音乐起播位置                |
| `bombarea(...)`            | 支持     | 独立视觉、独立判定的地雷 SkyArea          |
| `skynote(...)`             | 支持     | 天空点击／滚轮音符，计分和物量归 Tap      |

## 1. 基本规则

扩展语句写入 SPC V0 明文谱面。

- 时间单位均为毫秒；
- 小数毫秒按四舍五入处理；
- 空行、整行注释会被忽略。`#config` 谱头指令按声明解析；
- 其他行内第一个 `//` 及其后内容作为注释；`#` 只在行首具有注释语义；
- 语句名大小写不敏感；
- 未知语句或非法参数会报错。

推荐文本编码为 UTF-8；读取时也兼容 UTF-8 BOM 和 GB18030。

## 2. 基础音符与事件

以下语句属于基础谱面语法，扩展语句与它们共同使用。

### `chart`

```text
chart(bpm, meter)
```

必须作为第一条有效语句。`bpm` 和 `meter` 必须大于 0。

### `tap`

```text
tap(time_ms, width, lane)
```

- `width`：整数宽度；
- `lane`：`0..5`；
- 地面中心轨通常为 `1..4`，`0/5` 为左右侧轨。

### `hold`

```text
hold(time_ms, lane, width, duration_ms)
```

- `time_ms`：头部判定时间；
- `duration_ms`：持续长度，不能为负数；
- `lane`：`0..5`。

### 自由地键 `tap_f`、`bomb_f`、`hold_f`

```text
tap_f(time_ms, width, center, denominator)
bomb_f(time_ms, width, center, denominator)
hold_f(time_ms, center, width, denominator, duration_ms)
```

中心为 `center / denominator`，全宽为 `width / denominator`。三个参数都是整数，宽度与分母必须为正，持续时间不能为负。注意 Hold 先写中心。0 在第 0、1 轨接缝，0.5 在第 2、3 轨接缝，1 在第 4、5 轨接缝。

整颗音符采用一轨宽的地面素材横向缩放，跨侧轨仍在同一平面。只要与六轨范围 [−0.25, 1.25] 有实际重叠，就按覆盖轨判定，贴边不算。完全越界仍计入物量，不响应按键。Tap 和 Hold 的各判定点超窗后记 BREAK，Bomb 视为避开，记大 EXACT。普通 Auto 接管地键时均记大 EXACT。noinput、noclip 组仍不计分。

- Tap 与 Hold 各交给游戏一颗覆盖相同轨道的普通键。一次按下只消费一次。Hold 可在范围内换手，保持至少一轨按下。
- Bomb 沿用地雷判定，在触发窗内任一覆盖轨新按下即 BREAK。已按住另一轨也一样。

示例：

```text
tap_f(5000, 1, 1, 8)
bomb_f(6000, 2, 4, 8)
hold_f(6500, 4, 10, 8, 1800)
```

第一颗 Tap 位于第 1 轨中央，宽半轨。Bomb 以第 2、3 轨接缝为中心，覆盖这两轨。Hold 覆盖全部六轨，持续 1800 毫秒。

### `flick`

```text
flick(time_ms, center_numerator, denominator, width_numerator, direction)
```

- `center_numerator / denominator`：中心位置；
- `width_numerator / denominator`：宽度，实际宽度为
  `width_numerator / denominator`；
- `denominator` 必须大于 0；
- `direction=4`：向右；
- `direction=16`：向左。


### `skyarea`

自动分组形式：

```text
skyarea(time_ms,
        start_center_num, start_den, start_width_num,
        end_center_num, end_den, end_width_num,
        left_ease, right_ease, duration_ms)
```

显式组号形式：

```text
skyarea(..., duration_ms, authored_group)
```

- 中心位置和宽度均使用分数；
- `left_ease/right_ease`：`0` 线性、`1` SINE_OUT、`2` SINE_IN；
- 显式组号范围为 `0..4294967295`；
- 组号写 `-1` 等价于自动分组；
- 自动分组时，如果当前 SkyArea 的起点与上一段终点相差不超过 `2ms`，
  沿用上一组号，否则分配新组号；
- 同一 authored group 表示颜色和红色警告的身份，不强制把所有空间断开、
  时间不连续的对象合并为一个判定 block；
- SkyArea 实际连接、分叉和合流由运行时根据时间与空间几何分类；
- authored group 与 `timinggroup` 是两套独立概念：前者只表达作者组号，
  后者控制视觉流速和 `noinput` / `noclip` 模式；
- 时间顺序上，author group id 不应回退；出现回退时转换器会警告。

### `bpm`

```text
bpm(time_ms, bpm_value)
bpm(time_ms, bpm_value, beat_unit)
bpm(time_ms, bpm_value, beat_unit, mode)
```

- 组外：写入全局 BPM 事件；
- timing group 内：作为该组视觉流速的基础倍率；
- `mode=0` 为区段型 BPM；
- `mode!=0` 为过渡型 BPM；
- `bpm_value` 必须大于 0。

### `track`

```text
track(time_ms, multiplier)
```

- 组外：写入全局流速事件；
- timing group 内：写入该组独立流速；
- 只影响视觉滚动速度，不改变音符判定时刻；
- timing group 没有组内 `track()` 时默认倍率为 1.0。

### `lane`

```text
lane(time_ms, lane_index, enabled)
```

- `lane_index`：`0..5`；
- `enabled`：`0` 关闭，`1` 开启。

## 3. `timinggroup`

用于给音符建立独立的视觉流速时间线。推荐使用花括号块。

`timinggroup` 不是 SkyArea 的 authored group。它不会改写 `skyarea(...)`
最后一项作者组号，也不决定两个 SkyArea 是否在空间上连接。

### 语法

```text
timinggroup(id) {
    ...
}

timinggroup(id, noinput=true) {
    ...
}

timinggroup(id, noclip=true) {
    ...
}
```

也支持命名组：

```text
timinggroup("verse", noinput=true) {
    ...
}
```

兼容形式：

```text
timinggroup(id):
    ...
groupend()

timinggroup(id)
...
timinggroup()
```

- 推荐始终使用 `{ ... }`；
- `:` + `groupend()` 仅用于外部工程兼容；
- timing group 块不能嵌套；
- 数字 id 范围为 `1..16777216`；
- `timinggroup()` 将当前状态恢复到组外；
- 同一数字 id 在谱面后部再次出现时仍视为同一个组；
- 命名组按首次出现顺序分配内部数字 id，名称区分大小写。

### 默认速度

- 块内未写 `bpm()` 时，以谱面头部 BPM 作为该组基础 BPM；
- 块内未写 `track()` 时，组倍率为 1.0；
- 组内 `bpm()` 与 `track()` 合成该组视觉速度，不影响全局轨道速度；
- 主 group 的 `track()` 不会改变 timing group 的速度；
- 同一组再次出现时沿用该组之前的速度状态。

### 判定语义

普通 timing group：

- 视觉使用该组独立速度时间线；
- 点击、判定窗口和结算时间仍使用谱面 authored 时间。

`noinput=true`：

- 组内 tap、hold、flick、bomb、SkyArea 全部转成视觉物件；
- 不进入原版音符列表、判定记录、连击、计分或打击反馈；
- 正常出现并按 noinput 生命周期过线消失；
- 组内速度事件继续影响视觉移动。

`noclip=true`：

- 自动包含 noinput；
- 不判定、不计分、不产生判定反馈；
- 越过判定线后不立即消失，继续移动直至自然离开可视范围；
- 可裸写 `timinggroup(id,noclip)`，等价于 `noclip=true`。

### 投影与游玩镜像

```
timinggroup(7,noshadow=true,ignoremirror=true) {
    track(0,1)
    flick(2000,1,4,1,4)
}
```

- `noshadow` 关闭组内天空音符的地面投影。适用于 SkyArea、BombArea、Flick、Skynote 和 Line 已有的投影。音符本体、发光及判定保留。
- `ignoremirror` 让本组音符在系统镜像、练习镜像开启时仍按原方向游玩。轨道事件仍遵循原版规则，编辑器的手动水平镜像仍可用。
- 两项相互独立，默认关闭。裸写表示开启，也可用 `=true`、`=false`、`=1`、`=0`。同组重复声明应保持配置一致。可与模式和角度同时使用。

示例：

```text
timinggroup(8, noinput=true, noshadow=true, ignoremirror=true, anglex(150)) {
    track(0, 1)
    flick(3000, 1, 4, 1, 4)
}
```

上例中的 Flick 不参与判定，不显示投影，开启镜像后仍从原方向飞入。`noinput` 和 `noclip` 只需选用其中一种。

### 飞行角度

`anglex` / `angley`：

用于设置 timinggroup 内 Note 的视觉飞行方向。

```
timinggroup(1,anglex(500),angley(-100)) {
    flick(2000,1,2,1,4,1,2)
}
```

- 参数为带符号整数，单位为 0.1°：`500` 表示 `50°`，`-100` 表示 `-10°`；省略时为 `0`。
- `anglex` 调整来向的上下倾斜，`angley` 调整左右倾斜。正常正向接近、使用小角度时，正 X 抬高远端，正 Y 使远端偏左；负值反向。负速时表现随有符号飞行距离变化。
- 以音符落点为枢轴，先应用 X，再应用 Y，落点保持不变。
- 不改变判定时间、流速或音符本体朝向。
- 角度属于整组静态属性；同组应保持一致，不能用于逐段切换。大角度可能使轨迹离开视野。

示例：

```text
chart(120,4)

timinggroup(1) {
    bpm(0, 90)
    track(0, 0.75)
    tap(2000, 1, 1)
}

timinggroup(2, noinput=true) {
    tap(3000, 1, 1)
    hold(3500, 2, 1, 1000)
}

timinggroup(3, noclip=true) {
    skyarea(5000, 20, 100, 40, 20, 100, 40, 0, 0, 1500, 10)
}

timinggroup(4,anglex(900),angley(-900)) {
    flick(2000,1,2,1,4)
}
```

## 4. `bomb`

```text
bomb(time_ms, width, lane)
```

- `width`：整数宽度，不能为负数；
- `lane`：`0..5`；
- `0/5` 使用原版左右侧轨形态；
- 独立视觉和独立判定由扩展运行时处理；
- 不计入普通 Tap 的自动改写流程，但仍进入原版计分分类。

判定规则：

- 没有点击：在自身判定时刻记为大 EXACT/Shiny；
- 到 `time_ms` 时仍未记录到点击：最终记最高判定 `Shiny`
  （游戏中的大 EXACT/EXACT+ 等级）；
- 在 `[time_ms-100, time_ms]` 内发生新的按下：记 `BREAK`；
- 判定窗口开始前已经按住不会被当作新按下；
- 提前按下、窗口外按下或按住不放不会触发成功判定；
- `time_ms` 之后不会重新接受成功输入。

示例：

```text
bomb(1000, 1, 0)
bomb(2000, 2, 3)
bomb(3000, 1, 5)
```

## 5. `trackmove`

```text
trackmove(time_ms, x, y, z, angle_xoz, angle_yoz, angle_xoy, ease, duration_ms)
```

- `x/y/z`：轨道位移；
- `angle_xoz/angle_yoz/angle_xoy`：绕对应平面的旋转角度，单位为度；
- 六个运动参数全部为 `0`：返回初始轨道姿态；
- `duration_ms`：动画时长，不能为负数。

`ease`：

- `1`：三次方加速；
- `2`：三次方减速；
- `3`：线性；
- `0`：通常在 `duration_ms=0` 时用于立即到位；时长非 0 时当前实现走线性
  插值分支，建议优先使用 `1/2/3`。

多条非回正 `trackmove` 会相对当前姿态继续叠加。全零语句会插值回初始
姿态。只修改轨道与音符容器，不修改其他 UI。

## 6. `showtext`

### 谱面语句

```text
showtext(time_ms, id)
showtext(time_ms, id, size)
```

- `time_ms`：文本出现时间；
- `id`：文本样式 id；
- `size`：可选整数，大于 0 时覆盖文本文件中的字号。

### 文本文件

与谱面放在同一歌曲目录，推荐文件名：

```text
<谱面名>.text.json
```

同时兼容：

```text
<谱面名>.spc.text.json
```

示例：

```json
{
  "texts": [
    {
      "id": 1,
      "text": "Hello",
      "x": 0.5,
      "y": 0.12,
      "size": 6,
      "duration": 2500,
      "fadeIn": 300,
      "fadeOut": 400,
      "color": "#7FD4FF",
      "scale": 1.0,
      "shadow": true,
      "shadowAlpha": 0.55,
      "shadowScaleX": 1.8,
      "shadowScaleY": 2.8,
      "shadowOffsetY": 0.0
    }
  ]
}
```

字段默认值：

| 字段            | 默认值 |
| --------------- | ------ |
| `duration`      | `2000` |
| `fadeIn`        | `300`  |
| `fadeOut`       | `300`  |
| `x` / `y`       | `0.5`  |
| `size`          | `6`    |
| `color`         | 白色   |
| `scale`         | `1.0`  |
| `shadow`        | `true` |
| `shadowAlpha`   | `0.55` |
| `shadowScaleX`  | `1.8`  |
| `shadowScaleY`  | `2.8`  |
| `shadowOffsetY` | `0.0`  |

`x/y` 使用屏幕归一化坐标，推荐保持在 `0..1`，`y=0` 在顶部；坐标指向
文字可见包围盒中心，不是左上角。超出该范围不会被转换器直接拒绝，但文字
可能显示在屏幕外。

`duration` 从出现时刻开始计算，淡出发生在显示时长末尾。当前运行时把
`duration <= 0` 视为极长显示时间；如需普通定时文本，请填写正数。

文本配置根节点既可以是 `{ "texts": [...] }`，也可以直接是样式数组。
转换器会在写出谱面前检查缺失文件、无效 JSON 和缺失 id。

错误行为：

- SPCConverter 遇到缺失文本文件、无效 JSON、缺少引用 id 时拒绝输出谱面；
- 游戏运行时缺失文本文件时只忽略本谱 showtext；
- 文本文件存在但无效或缺少 id 时显示错误面板并阻止正常游玩。

## 7. `setcolor`

```text
setcolor(time_ms, skyarea_group, #RRGGBB)
setcolor(time_ms, skyarea_group, #RRGGBBAA)
setcolor(time_ms, group, #RRGGBB[AA], edgeGlow=0, glow=1, skyarea)
setcolor(time_ms, group, #RRGGBB[AA], line)
```

- 负时间设定该组的出场默认色，非负时间从该时刻起替换它。多条指令按时间顺序生效，同刻以文件靠后的指令为准；
- 默认按 `skyarea(...)` 最后一项 authored group 匹配；几何相连但组号不同的
  SkyArea 不会被这条语句合并；
- 目标类型写在最后。省略或写 `skyarea` 时匹配天空区，写 `line` 时匹配 `line(...)` 的 groupId；
- 六位颜色继承目标原有透明度，八位颜色的 Alpha 显式覆盖基础填充透明度；
- 原版离区变红和判定警告继续使用红色插值；
- 共享判定线光带纹理不随该语句改色。

- `edgeGlow=0` 仅隐藏天空区边缘光。`glow=0` 保留现有关闭表面光纹的效果。两项均为可选，默认开启，可以同时写。
- 第四位裸写 `0` 或 `1` 时表示 `edgeGlow`。开关值也接受 `true/false`、`yes/no`、`on/off`。
- 明文源重新打包后可表达这两项独立设置，也保留六位继承和八位显式的差别。

示例：

```text
setcolor(-1, 10, #5FD4FF)
setcolor(2000, 10, #FF3050)
setcolor(4000, 10, #3080FF, 0)
setcolor(6000, 10, #3080FF80, edgeGlow=0, glow=1, skyarea)
setcolor(0, 20, #FF3050, line)
```

## 8. `line`

```text
line(time_ms, start_x, start_y, start_x_den, start_y_den,
     end_x, end_y, end_x_den, end_y_den, ease, duration_ms, groupId)
```

- `time_ms`：线头到达判定线的时间；
- `start_x/start_y`、`end_x/end_y` 与对应 `_den` 构成坐标分数；
- `start_x/end_x`：`0..1` 对应轨道左右，允许超界；
- `start_y/end_y`：`-0.2` 为轨道地面层，`1` 为天空判定层，允许超界；
- `ease`：`s`、`si`、`so`、`sisi`、`siso`、`sosi`、`soso`、`b`；
- `groupId`：供 `setcolor(..., line)` 匹配；
- 线宽固定为轨道宽度的 `1/100`；
- 只作为装饰视觉，不判定、不计分、不产生 record；
- 随所在 `timinggroup` 的 `W(t)` 飞行，并使用与 noinput/noclip SkyArea
  相同的 `Scale` 和 lead，不另做全局时间反解；
- 普通 line 受 `hidegroup` 影响；noclip line 忽略 hidegroup 视觉过滤；
- `duration_ms`：线头到线尾的视觉时长，允许为 `0`；
- `duration_ms=0` 按 `1ms` 的普通 line 流程处理，至少保留一个可见帧；
- `timinggroup` 流速为 `0` 时 line 停在当前位置，直到 authored 尾部
  时间结束；
- 当前不启用额外外扩羽化；线宽保持轨道宽度的 `1/100`。
- group>0 且 `W(start)<0` 的历史后段保留，不从判定线裁掉；
- noclip line 过线后不消耗、不受 authored 尾部隐藏，直到整条离开可视
  窗口并超过 noclip 回收时间后才销毁。
- y 轴坐标系以 `y=-0.2` 为地面层，`y=1` 为天空判定层。
- `arctype=true` 的装饰线使用`#9178AA7D` 作为**默认色**；

缓动分别作用于 X/Y：

- `s`：X、Y 均为线性；
- `si`：X 为 `sin`，Y 为线性；
- `so`：X 为 `1-cos`，Y 为线性；
- `sisi`：X、Y 均为 `sin`；
- `siso`：X 为 `sin`，Y 为 `1-cos`；
- `sosi`：X 为 `1-cos`，Y 为 `sin`；
- `soso`：X、Y 均为 `1-cos`；
- `b`：保持方向无关的慢起、快中、慢收。

示例：

```text
line(1000, 200, 0, 1000, 1000, 800, 1000, 1000, 1000, si, 800, 20)
setcolor(0, 20, #FF3050, line)
```

## 9. `scenecontrol`

第二个参数指定子模式。`trackdisplay` 控制轨道，`huddisplay` 控制游玩信息，`hidegroup` 和 `alpha` 控制时间组，`screen` 控制画面效果。

```text
#config ONLY_ANOMALY=true
chart(150, 4)
```

`#config ONLY_ANOMALY=true` 写在 `chart(...)` 之前，作用于整张谱面的 `screen` 和 `huddisplay`。两者仅在异象重演时生效，普通游玩、独立练习和独立回放均不执行。省略或设为 `false` 时不作此限制。其他子模式不受影响。

### HUD 透明度

```text
scenecontrol(time_ms, huddisplay, duration_ms, alpha[, target])
scenecontrol(1000, huddisplay, 1500, 0)
scenecontrol(1000, huddisplay, 0, 255, song)
scenecontrol(3000, huddisplay, 1500, 255)
```

省略目标等同于 all。score 为分数，song 为歌曲信息，clear 为通关状态，combo 为连击。仅这四组受控，轨道、判定提示和操作按钮保留。透明度为 0 到 255 的整数，0 隐藏，255 恢复原显示。持续时间为非负毫秒，0 立即切换。每组从当前透明度继续线性过渡，同刻按书写顺序处理。

上例在第 1 秒开始隐藏 HUD，歌曲信息保持显示，第 3 秒起全部恢复。

### 轨道透明度

```text
scenecontrol(time_ms, trackdisplay, duration_ms, alpha)
```

- `alpha`：`0..255`；
- `255` 为正常显示；
- `0` 为完全透明/隐入黑色；
- `duration_ms=0` 时立即切换；
- 多次指令从当前实际透明度继续过渡；
- 轨道本体、侧壁、高亮、小节线和轨道阴影一起过渡；
- 音符、判定线、天空指针、HUD、打击特效和判定文字不隐藏。

带 groupId 的 scenecontrol 子模式只允许显式声明的非主组。主组 0 不能作为目标。

### 显式隐藏 timing group 视觉

```text
scenecontrol(time_ms, hidegroup, groupId, flag)
```

- `flag=1`：隐藏视觉；
- `flag=0`：恢复视觉；
- groupId 填明文显式声明的非主组数字编号；
- 只过滤 spawn/render 列表；
- 判定列表、record、计分、连击和打击特效保持正常。

### 分组透明度

~~~
scenecontrol(time_ms, alpha, groupId, duration_ms, alphaByte)
~~~

- groupId 填明文声明的非主组数字编号或具名组名称。语句所在组与受控组各自独立。
- alphaByte 为 0–255，作为最终视觉透明度的乘数，默认 255。0 完全透明，255 保留原透明度。原材质、原 Alpha 及 setcolor 先各自生效。
- duration_ms 为线性过渡时间，单位毫秒。0 立即切换。过渡被打断时，从该组当刻的值继续。同刻的指令按明文顺序生效。
- 只影响呈现，音符的判定、连击和计分继续运行。

~~~
scenecontrol(1000, alpha, "verse", 500, 128)
scenecontrol(2500, alpha, "verse", 300, 255)
~~~

### 演出效果

```text
scenecontrol(time_ms, screen, source.effect, params..., transition_ms)
scenecontrol(time_ms, screen, stop, source.effect)
scenecontrol(time_ms, screen, clear, 0)
```

- `stop` 停止指定效果，`clear` 清除全部画面效果。
- 子效果、过渡参数和自制谱重演开关见 [SCREEN 作者手册](SYNTAX_SCREEN.md)。

## 10. `audiooffset`

```text
audiooffset(offset_ms)
```

- 谱面级设置，只接受第一条；
- 后续重复的 `audiooffset(...)` 不会覆盖第一条；
- 正值：gameplay 音乐延迟指定毫秒后再起播；
- 负值：gameplay 音乐从歌曲内部对应位置开始；
- 不改变谱面时间、音符、判定窗口、进度或 UI；
- 不影响选歌 preview、UI 音效和打击音效。

示例：

```text
audiooffset(250)
```

表示谱面时钟先运行 250ms，音乐随后开始。

```text
audiooffset(-500)
```

表示谱面 0ms 时音乐从歌曲 500ms 位置开始。

## 11. `bombarea`

```text
bombarea(time_ms, start_center_num, start_den, start_width_num,
         end_center_num, end_den, end_width_num,
         left_ease, right_ease, duration_ms[, groupId])
```

各参数与 `skyarea(...)` 相同。

判定规则：

- 每个判定点独立判定。游标位于雷区内，或两帧之间扫过雷区，记 BREAK；避开则记大 EXACT。
- 画面按最近一次判定更新。前一次碰雷不影响后续判定，尾点判定后结束。

示例：

```text
bombarea(4000, 1, 4, 1, 3, 4, 1, 0, 0, 1500, 10)
```

## 12. `skynote`

```text
skynote(time_ms, center_num, denominator, width_num)
```

- 本体固定在 Flick 所在的天空平面；中心为 `center_num / denominator`，宽度为 `width_num / denominator`。
- 判定音效与 Tap 相同。

判定规则：

- 鼠标位于音符横向范围内时，左键按下或滚轮上／下均可判定；长按左键不会重复触发。
- 仅接受含边界的 ±100ms，命中即为大 EXACT；过早输入忽略，晚于 100ms 仍未命中才判 Miss。同一操作允许命中多个重叠 Skynote。
- Skynote 的具体判定数量在最终结算中归属于 Tap 一栏。
