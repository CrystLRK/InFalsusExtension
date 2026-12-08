# EmbeddedShaderBundle.cs

> 源码：`InFalsusChartExt/Core/Native/EmbeddedShaderBundle.cs`
> SHA256：`E79CC38E8DBD13D492BBC32F3291084960B3CD1391C4C4F05FA28AFFB8A05AA8`
> 代码行数：64

## 2026-12-08 分组透明度

读取并校验本程序集中的 Shader 包，使用已核对的 Unity 6000.3 原 span 接口。每个调用方持有自己的包和 Shader，首次访问加载一次。无游戏目录写入或资源热扫描。
