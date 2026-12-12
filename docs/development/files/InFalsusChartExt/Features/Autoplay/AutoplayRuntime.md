# AutoplayRuntime.cs

> 源码：`InFalsusChartExt/Features/Autoplay/AutoplayRuntime.cs`
> SHA256：`49488DD95D2B8B83F294866FA42C7ACF3B340DF7BB4E826EFACF24D94B769050`
> 代码行数：580

会话 All/Ground/Sky 互斥范围叠在 Off/Auto/Engine 上。Sky 进入或退出仅在 RD、Engine 自有地面槽均无成功写入待收尾时处理；忙时不改范围。Sky 不调用旧整表释放，Auto outcome 在读取原生槽前只允许 Type 4/5，managed 独占天空仍由原所有者。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。

ENGINE 接管天空输入时向扩展设备动作订阅清理缓存。只有从该状态进入或退出时执行，GROUND ONLY 保留玩家控制，其他自动档保持各自取输入方式。此处只完成扩展 Skynote 动作入口。

ENGINE 全量和 SKY ONLY 先取得当前 GameScene 的键盘接收器租约，才合成输入或扩展自动结果。GROUND ONLY 沿原输入路线。局切换及模式关闭释放租约。

回放局的天空判定不启用自动游玩的输入。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。
