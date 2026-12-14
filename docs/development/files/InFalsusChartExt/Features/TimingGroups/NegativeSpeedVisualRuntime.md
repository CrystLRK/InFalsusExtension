# NegativeSpeedVisualRuntime

> 源码：`InFalsusChartExt/Features/TimingGroups/NegativeSpeedVisualRuntime.cs`
> SHA256：`492D20EEA88BAE0FDFA260EE74DC28DB4C08703BAC3B92702FE4C1E3A6849A3D`
> 代码行数：1637

## 所有权与生命周期

`EnsureChart` 依当前谱世代和已有 signed 时间轴生成目标，`Tick` 复核编译槽的 note ID，再查询原可见窗口。负速普通 Hold 在 Track 变化、换谱重建或停用时释放独占克隆、材质和姿态状态。负速 Sky 的既有原生镜像及数据编辑路径独立于 Hold 的姿态接点。

## 端点与提交

`UpdateEntry` 用现有逻辑组 W(t) 读作者起尾。判定前由起尾端点组成直条包络，判定中由判定线和剩余尾端组成，仍取低端建条。`UpdateHold` 传同一长度、`DepthFactor`、零进度、当前判定、原宽度、原模式和作者时钟给独占克隆的 `HoldNoteV2._cZ`，保留该实例的原生 ABC 槽、材质、纹理和启停。

只有既有 type 2 克隆、宿主父级就绪、单位模板根及非零时间组角使用 `OwnedHoldIntervalFlight`。它接收原直条低端的 signed distance，在现有 ABC 父级变换飞行轴，guide 使用既有锚点。未配置组、零角、未知层级继续原呈现。正速原生 Hold、NOINPUT/NOCLIP Hold、隐藏和判定合同沿各自入口。

## 核对

源码调用链、Steam 1.0.7 对应 IDA、实装三套 Hold 模板、抽取的实际 ABC 顶点及独立 Unity 测试见 Extension 1.0.0 第10项续作回执。全曲实机、实际 Hold 着色及两加载器场景验收仍由用户执行。

## 2026-12-08 分组透明度

显式 Alpha 目标组的已有区间 Hold 完成姿态和按住外观更新后，统一提交组值给 OwnedHoldOpacity。入口和速度逻辑保持，独立材质随显示对象回收。

## 2026-12-10 回放定位与 SETCOLOR

归还预览移交时的镜像租约与独立可见对象，保留变速事件和编译槽。

## 2026-12-12 练习预览与继续原局

IsIndependentSky 只读查询当前谱的独立天空区登记，供预览排除对应原生记录。沿用 RegisterIndependentSky 和切谱清空的生命周期，不按碰巧相同的编号排除独立物件。核验混合负速天空区只画一次。

## 2026-12-12 练习控制四项反馈修订

负速 Hold 保持既有端点、形状和按压逻辑。开启保持流速的变速练习只为独立 Hold 的纹样重复参数提供原始深度。

## 2026-12-13 HUD、自由地键和自动游玩

独立长条排除重复的负速 Hold 外观。普通负速长条不变。

## 2026-12-13 启动立绘、时间组和连续渲染

负速独立区按组省去地面投影。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0012`, `IfceRef0021`, `IfceRef0022`, `IfceRef0024`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0223`, `IfceRef0252`, `IfceRef0370`, `IfceRef0371`, `IfceRef0377`, `IfceRef0378`, `IfceRef0379`, `IfceRef0380`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
