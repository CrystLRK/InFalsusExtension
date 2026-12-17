# EmbeddedShaderBundle.cs

> 源码：`InFalsusChartExt/Core/Native/EmbeddedShaderBundle.cs`
> SHA256：`BC537195472594EAF79560E5C101070196BF8AD5D2876C8040FB32AD3AAE7D36`
> 代码行数：72

## 2026-12-08 分组透明度

读取并校验本程序集中的 Shader 包，使用已核对的 Unity 6000.3 原 span 接口。每个调用方持有自己的包和 Shader，首次访问加载一次。无游戏目录写入或资源热扫描。

## 2026-12-17 Steam 1.5 首轮

新 Unity 包装器改用 Object.MarshalledUnityObject.Unmarshal 取回已加载的对象。保留类型、有效性检查及资源清理。
