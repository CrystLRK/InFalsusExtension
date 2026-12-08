# AutoplayRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplayRuntime.cs`
> SHA256：`406F19BDABBCD151C66743C99C7C185C2B4076F51556122714813B0FF2629465`
> 代码行数：551

会话 All/Ground/Sky 互斥范围叠在 Off/Auto/Engine 上。Sky 进入或退出仅在 RD、Engine 自有地面槽均无成功写入待收尾时处理；忙时不改范围。Sky 不调用旧整表释放，Auto outcome 在读取原生槽前只允许 Type 4/5，managed 独占天空仍由原所有者。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。
