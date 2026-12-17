# AutoplayScoreGuard.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplayScoreGuard.cs`
> SHA256：`1B2EAB51EC9CB6F5D0595B135F1B1BF787F9E6F7AC7AD1ECB3A189EA736FA452`
> 代码行数：305

既有 MarkUsed 首次实际使用锁存保留，结果标签按当时 scope 增加 SKY ONLY。没有新存档、计分或结果写入口，Off 及生命周期仍沿旧 guard。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

## 预测分显示

沿现有 MarkUsed 的真实自动行动记号增加只读消费的 UsedAutoplayThisChart，供预测 HUD 判定整局资格，和原 SuppressScores 设置独立。既有 BeginChartSession 重置该值；MarkUsed 早返回、save freeze、结果状态和存档逻辑原样。一个布尔赋值，无逐帧扫描。测试与回退见 implementation/assist/hud。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0010`, `IfceRef0026`, `IfceRef0224`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 1.5 包内列表、界面与加载页

1.5 主线程更新扩展重载提示、自动计分警告和非交互结算角标。仅显示时建 Canvas，恢复或退出释放。关停时先撤加载视图再释放字族。检查重复进出与正常结算。
