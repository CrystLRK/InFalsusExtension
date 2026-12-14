# AudioOffsetRuntime.cs

> 源码：`InFalsusChartExt/Features/Audio/AudioOffsetRuntime.cs`
> SHA256：`1DE6B48BC039E8237B44B7977458222476BB8BC120ECA7B0EABF1671B47F1DC1`
> 代码行数：226



## 2026-12-10 回放定位与 SETCOLOR

本回放占有实际控制器和声道期间由定位流程管理偏移，普通音频沿原偏移路径。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放游标、预览表演

音频偏移继续读实时谱时，不读取拖动预览时钟。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0003`, `IfceRef0027`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
