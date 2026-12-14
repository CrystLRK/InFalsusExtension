# CustomLibrarySceneHandleField.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibrarySceneHandleField.cs`
> SHA256：`9489281F01B8A0AE91416364EC5A8395A8E4DFCAC0F19099C21DAE3659B8011A`
> 代码行数：62

## 职责与生命周期

独立重载_IPA写集：构造核对非静态字段、实际泛型class与24字节原生大小；Read采用field_get_value_object已装箱返回；Write/Clear使用metadata setter并读回比对，GC根覆盖写入，拒绝覆盖不同operation。仅自有卸载使用，正常流程不Hook；O(1)操作，真实写屏障待实机。

回退：214732b源码前像/backups/hotreload_scene_operations_20261130；旧版含已知重载失败，不标安全稳定。

自查补充：同一24字节安全写集支持仅_IPA/_iPA两目标。_iPA只在确认原生请求已清空、operation终态失败且未注册目标时转交失败引用清理，正常成功加载句柄仍归原生。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0104`, `IfceLookup0105`, `IfceRef0090`, `IfceRef0091`, `IfceRef0092`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
