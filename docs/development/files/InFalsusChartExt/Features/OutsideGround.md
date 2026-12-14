# OutsideGround.cs

> 源码：`InFalsusChartExt/Features/OutsideGround.cs`
> SHA256：`BFEF63C452DCFD253DC7D853E61E715FD928BBD79E7BC681C08AF896B3DA61A4`
> 代码行数：197

## 2026-12-14 本轮变更与验证

Create 与 Bind 在编译后绑定被分流的无轨键。Current 复核播放器、编译对象与代次。Advance 用两个优先队列按实际到期顺序消费。Step 重读 _XC 和当前池，提交无轨表现，失败回滚，最后一点退休。空间随目标数量变化，单点调度对数成本。验证换池、暂停、跨帧、重试、手动、自动与回放。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0223`, `IfceRef0224`, `IfceRef0233`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0265`, `IfceRef0266`, `IfceRef0267`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
