# Projection.cs

> 源码：`InFalsusChartExt/Binding/Projection.cs`
> SHA256：`7E96F1218A5F01549B6AE04074EB8E49BC04E836B7B5EA10F9A40644846C16CF`
> 代码行数：136

## 2026-12-14 启动映射

构建把模组的游戏引用、嵌套和泛型类型、字符串与回调换成稳定槽。启动只对内嵌自有模板逆向绑定一次，写入内存，读写流与 Cecil 解析器及时释放。外部映射仅提供标识，不含可执行模板。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
