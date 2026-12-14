# NativeAbiProfile.cs

> 源码：`InFalsusChartExt/Compatibility/NativeAbiProfile.cs`
> SHA256：`586B8A9A9CBBC163290A508E226BD3A015E8E9DE862282A712FA134461E9643B`
> 代码行数：371

## 2026-12-14 版本校验

版本 2 的正文可选 verifiedFeatures 字符串数组。按 VerifiedFeature 枚举名精确匹配，缺失或空表不授权。未知名、数字和组合写法按无效配置处理。仅在首次匹配并复核双指纹后解析，结果随选中的 ABI 缓存，运行期不扫描文件。两份配置的能力、方法与布局分开保存。
