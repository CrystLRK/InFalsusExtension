# RuntimeHost.cs

> 源码：`InFalsusChartExt/Binding/RuntimeHost.cs`
> SHA256：`F5B79372C51B822C37431D0E86FD9D7917DA9D769F73C220223F8ABE8A2E959D`
> 代码行数：80

## 2026-12-14 启动映射

在加载器上下文中载入内存模块。缓存更新、场景、焦点和退出委托。启动失败清理，卸载清空委托。不可热换 Profile。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

先由游戏和元数据双哈希选出唯一 Profile。缺省沿用 IFCE.Runtime，layerCanvas 只取 IFCE.LayerCanvas。未知值或缺失模板停止绑定，工具和宿主共用选择规则。
