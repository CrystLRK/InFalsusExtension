# PracticeNativeFrame.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeFrame.cs`
> SHA256：`19066B9B67E4610671CFF0D1CE44D90A2E94BE9B222F2A3DC72659E869F9FBCB`
> 代码行数：365

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习区间、流速与可达分

只在调整局按实时记录池容量、已处理数、六类计数和反馈队列判断结束。首次到 B 仍有缺口和超时分别输出计数。未经调整的原局及回放封存继续使用原规则。

## 2026-12-12 练习与回放控制改版

练习倍速按帧分别记录音频时钟、判定与反馈的用时。计时沿原执行顺序插入，不修改分值、音符或判定窗口。

## 2026-12-12 练习控制四项反馈修订

普通练习与调整后的练习都由 DrainFeedback 交给原生 _Mk 显示连击。UpdatePresentation 不再逐帧关掉连击父节点。二连显示及断连重置由游戏决定。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0004`, `IfceRef0008`, `IfceRef0010`, `IfceRef0026`, `IfceRef0028`, `IfceRef0041`, `IfceRef0084`, `IfceRef0136`, `IfceRef0145`, `IfceRef0169`, `IfceRef0172`, `IfceRef0203`, `IfceRef0222`, `IfceRef0224`, `IfceRef0225`, `IfceRef0226`, `IfceRef0229`, `IfceRef0230`, `IfceRef0231`, `IfceRef0232`, `IfceRef0244`, `IfceRef0245`, `IfceRef0266`, `IfceRef0267`, `IfceRef0268`, `IfceRef0270`, `IfceRef0271`, `IfceRef0272`, `IfceRef0274`, `IfceRef0275`, `IfceRef0276`, `IfceRef0277`, `IfceRef0278`, `IfceRef0279`, `IfceRef0280`, `IfceRef0281`, `IfceRef0282`, `IfceRef0283`, `IfceRef0284`, `IfceRef0285`, `IfceRef0286`, `IfceRef0287`, `IfceRef0288`, `IfceRef0289`, `IfceRef0290`, `IfceRef0291`, `IfceRef0292`, `IfceRef0293`, `IfceRef0294`, `IfceRef0295`, `IfceRef0296`, `IfceRef0297`, `IfceRef0298`, `IfceRef0299`, `IfceRef0300`, `IfceRef0301`, `IfceRef0302`, `IfceRef0303`, `IfceRef0304`, `IfceRef0305`, `IfceRef0306`, `IfceRef0307`, `IfceRef0308`, `IfceRef0309`, `IfceRef0310`, `IfceRef0311`, `IfceRef0312`, `IfceRef0313`, `IfceRef0314`, `IfceRef0315`, `IfceRef0316`, `IfceRef0317`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新判定、输入栈或场景层接口编译，未核实的设置与回放入口保持关闭。不得以绑定检查替代练习和回放实机验收。
