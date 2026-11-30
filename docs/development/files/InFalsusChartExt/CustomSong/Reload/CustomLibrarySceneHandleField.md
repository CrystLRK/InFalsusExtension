# CustomLibrarySceneHandleField.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibrarySceneHandleField.cs`
> SHA256：`0287CB44DCF2C76B628631F38CB894EDB64C1C7FDC5AB7A936CA4256A3C593E6`
> 代码行数：62

## 职责与生命周期

独立重载_IPA写集：构造核对非静态字段、实际泛型class与24字节原生大小；Read采用field_get_value_object已装箱返回；Write/Clear使用metadata setter并读回比对，GC根覆盖写入，拒绝覆盖不同operation。仅自有卸载使用，正常流程不Hook；O(1)操作，真实写屏障待实机。

回退：214732b源码前像/backups/hotreload_scene_operations_20261130；旧版含已知重载失败，不标安全稳定。

自查补充：同一24字节安全写集支持仅_IPA/_iPA两目标。_iPA只在确认原生请求已清空、operation终态失败且未注册目标时转交失败引用清理，正常成功加载句柄仍归原生。
