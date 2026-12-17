# ReplayMeasureLines.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayMeasureLines.cs`
> SHA256：`23E9AFAF6595500CAAB719B8A588FE0BA9786C5AC16FF6C6BF95E5A88ABD9D37`
> 代码行数：194

## 2026-12-12 练习与回放游标、预览表演

读取当前编译的小节线和速度数据，按预览时刻回绘地面与侧面专用线池。

## 2026-12-14 启动映射

实例初始化时从 Replay 节读取五个匹配的地址。绘制沿用原有缓冲及节拍数据，逐帧不读取 JSON。

本文件涉及的标识为 `IfceRef0028`, `IfceRef0222`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 轨道池、HUD 与回放版本提示

Present 按 Track 取双专用池和已核侧轨姿态。先验证两个不同池再开作用域，已打开部分逆序结束。换池清 Transform 缓存，时钟和原小节数据保留。核练习与回放预览、失败及取消。
