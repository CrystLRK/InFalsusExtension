# InstalledChartMember.cs

> 源码：`InFalsusChartExt/Core/ChartFormat/InstalledChartMember.cs`
> SHA256：`C222D460FD5FC5E7A635860CE79BA9B2285CA0D99196D73A9545621FB5CBAD16`
> 代码行数：85

通过原版容器读取已安装的谱面成员。复用原读模式和安全尺寸界限，归还成员句柄。练习和回放共用该只读资源入口。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0004`, `IfceRef0005`, `IfceRef0014`, `IfceRef0015`, `IfceRef0016`, `IfceRef0017`, `IfceRef0018`, `IfceRef0019`, `IfceRef0020`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 自制曲库启动闪退

首次有效的官谱读取请求按 Profile 获取已验证方法。Lazy 缓存，失败时警告一次，打开成员前返回 false。原有读取标志、长度与释放路径不变。
