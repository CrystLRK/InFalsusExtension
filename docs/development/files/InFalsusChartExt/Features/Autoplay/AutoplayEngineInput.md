# AutoplayEngineInput.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplayEngineInput.cs`
> SHA256：`ACA7804199F97CC80ADDCA8230C0FB1F97629622A0A372BB6E7EA84F13C96231`
> 代码行数：1358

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
