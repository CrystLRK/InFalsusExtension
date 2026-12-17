# AutoplayEngineInput.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplayEngineInput.cs`
> SHA256：`6C54962AD2E47229207BBC45DB95DBE69819436FB6F44A8AC153432089F98E8C`
> 代码行数：1477

以 Active 中 IsGround/Pressed 的成功写入判据报告占用，未写候选可无原生操作丢弃。Sky 跳过地面 drive/过期和 consume，保留同一原天空定位及 BombArea 避让。Sky 未有目标及 BombArea 时停止空闲归中以避免无对象的模拟使用。跨到 Ground 退役自己的天空手势。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-13 HUD、自由地键和自动游玩

游标用判定传入时钟，活动范围按尾点退出，重合就近，Flick 按实际完成退役。轮椅地键在判定前按时间、宽度和源序分配未占用轨。按下与松开写入对应事件时间，结束释放本局状态。

## 2026-12-13 启动立绘、时间组和连续渲染

ENGINE 有界同刻窗口比较两向折返成本，夹持冲突时按剩余帧提前转移，沿用炸区与原生 final。记录近八次输入，最多六次 BREAK，在清理时汇总。

## 2026-12-13 天空镜像与自动判定

UpdateCursor 同时读取当前雷区窗口及待点天空键，TryGetManagedSkyRange 排除雷区。ChooseTarget 约束同侧扫过区及可达区间，预留判定容差；无法通过时保留可见游标。不改变原移动限幅，取消动作时清窗口。验证跨帧、夹击和目标重叠。

## 2026-12-13 普通 Auto 中线与外置字库

普通 Auto 和练习中的普通 Auto 共用 TickCursorOnly → UpdateCursor。存在活动 SkyArea 且当前未执行 Flick 手势时，取可达水平范围的中心。重合取交集中点，无交集沿用 preferred 选区。后续 SkyArea 和 Flick 的预定位仅在没有活动天区时接管普通移动。已生效的手势、ChooseTarget 的 Skynote 和 BombArea 约束、MoveCursor 限幅与注入路径保持。ENGINE、仅地键、手动与回放均不使用本次新增的中线分支。既有 CancelSkyGesture 清理窗口，未增加跨帧状态、扫描、分配或判定写入。验证两种镜像、相交与分离、转向、雷区、点击、Flick、重开及 ENGINE 对照。

## 2026-12-14 普通 Auto 的游标计时

同帧内，InputManager 重派的鼠标事件可能先于 GameScene.Update 触发 _Oz，沿用上次真实移动的时间。TickCursorOnly 仍只处理首个有效调用。UpdateCursor 在普通 Auto 正常局（全自动或仅天键）用 _sg._A 的当前秒数计算移动间隔，_gestureClock 留给 InjectMouseDelta 的 _Mz。ENGINE 和练习保留手势时钟。谱面位置仍由 nowMs 决定。非有限时间直接返回，不写入上次有效时间。保留首步 1/60 秒、间隔限幅、取消和切谱重置。没有新状态、扫描或挂点，每个有效普通 Auto 帧增加一次计时读取。局部验证覆盖旧鼠标事件先到、镜像、持续移动、暂停恢复、手势、练习和 ENGINE，实际轨迹与时延由玩家验收。

## 2026-12-14 曲师全场景及同向多 Flick

UpdateCursor 在原 SkyWindow 内用 FlickChord 记录最早同刻同向 Flick 的方向和两端。TrackChord 保留已启动组的范围，RouteChord 按实际位置确认预定位、单向扫过与着陆，按剩余帧分配位移并保留 0.25 上限。成员提前 final 不会让游标折返。单键、混向、相邻但不同刻的组沿用原路径。活跃天区、雷区及 Skynote 仍限制目标。只使用既有模拟输入，ENGINE 不改判定记录。普通 Auto 与 ENGINE 沿用各自时钟，取消、倒退、重开和关闭由 CancelSkyGesture 清理值类型状态，无新集合。局部验证包含 Testify 第四档双向密集组、低帧率、撤销、部分退役、普通及混向、EOM 天区。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0004`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0034`, `IfceRef0041`, `IfceRef0203`, `IfceRef0222`, `IfceRef0223`, `IfceRef0224`, `IfceRef0230`, `IfceRef0231`, `IfceRef0232`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 天空区、Line 和 SHOWTEXT

UpdateCursor 对受管非雷区使用原时刻 RangeAt 与谱面提前量，折返和负速不会因视觉端点顺序丢失。普通 Auto 和 ENGINE 各自的策略与优先级保留。验证头前、折返、交集、尾后和雷区。
