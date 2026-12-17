# SkyBlockJudgeRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockJudgeRuntime.cs`
> SHA256：`4A176E581D4D99246986851CDD4374BEDC13575858140855AF229088A07F40DE`
> 代码行数：1440

分组天空自动命中复用 Autoplay 的天空接管准入，在 ENGINE 接收器未取得归属时不主动命中。普通游玩、Ground Only 和旧 AUTO 语义保持。

## 2026-12-10 回放定位与 SETCOLOR

追赶输入维持实际判定与状态，跳过历史瞬态输出。

## 2026-12-13 天空镜像与自动判定

CollectBombWindow 用按时间排列的本局成员滚动查询。ConsumeLayerRecords 对每个雷区原生到期记录独立调用 BombGrade，含 0.02 容差与上一帧扫过；普通 Auto 给 6，手动及 ENGINE 触碰给 1。入队失败恢复，CommitBombPoint 防旧点覆盖。排除长按反馈。RefreshBombColors 从 _QnA 的天空槽找在场雷区，按最近点更新并在尾点退役。重试和倒退清窗口。验证跨帧、逆序重试、回放、首尾。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0038`, `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0223`, `IfceRef0233`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0265`, `IfceRef0333`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 天空区、Line 和 SHOWTEXT

受管 BombArea 显示取最近点，未判和避开为暗红，触碰为黑，下一点可恢复。RefreshBombColors 先清理退役再绑定，尾点结束。保持原判分和扫过检查。验证避开、触碰、乱序、尾点和复用。
