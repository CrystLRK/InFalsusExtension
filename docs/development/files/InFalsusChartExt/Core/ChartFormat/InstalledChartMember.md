# InstalledChartMember.cs

> 源码：`InFalsusChartExt/Core/ChartFormat/InstalledChartMember.cs`
> SHA256：`5592383849A2AB9811E90C69872111F27301254AB85B651F0018064EDB6E1C58`
> 代码行数：68

通过原版容器读取已安装的谱面成员。复用原读模式和安全尺寸界限，归还成员句柄。练习和回放共用该只读资源入口。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0004`, `IfceRef0005`, `IfceRef0014`, `IfceRef0015`, `IfceRef0016`, `IfceRef0017`, `IfceRef0018`, `IfceRef0019`, `IfceRef0020`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
