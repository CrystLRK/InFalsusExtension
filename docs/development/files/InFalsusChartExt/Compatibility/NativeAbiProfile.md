# NativeAbiProfile.cs

> 源码：`InFalsusChartExt/Compatibility/NativeAbiProfile.cs`
> SHA256：`564BB42E823FF14243BCD830D69C1E2F1BB973A7B8147449C5690A7E4CF56258`
> 代码行数：240

## 2026-12-14 版本校验

版本 2 的正文可选 verifiedFeatures 字符串数组。按 VerifiedFeature 枚举名精确匹配，缺失或空表不授权。未知名、数字和组合写法按无效配置处理。仅在首次匹配并复核双指纹后解析，结果随选中的 ABI 缓存，运行期不扫描文件。两份配置的能力、方法与布局分开保存。

## 2026-12-14 启动映射

Activate 仅消费宿主已选的同一份字节与双哈希，不再二次读盘。重复目标、未知功能和版本错配均拒绝。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
