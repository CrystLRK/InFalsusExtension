# PracticeNativeLoad.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeLoad.cs`
> SHA256：`FA5835124E23BA0A50198B8E37EEB2A155B313C50E1CDA50E4F9DFBA412B94C0`
> 代码行数：266

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放控制改版

在同步安装期间按当前线程、场景、歌曲和玩家实例核对镜像请求。首次记录游戏传入值，后续只在匹配时替换当次编译参数，离开作用域即清理。

## 2026-12-14 字形及录制诊断

用练习加载实例区分每次转场，覆盖提交失败、目标失败、完成和释放。测试官谱不接管以及自制练习重进。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0008`, `IfceRef0009`, `IfceRef0012`, `IfceRef0013`, `IfceRef0028`, `IfceRef0033`, `IfceRef0034`, `IfceRef0035`, `IfceRef0043`, `IfceRef0044`, `IfceRef0056`, `IfceRef0057`, `IfceRef0063`, `IfceRef0064`, `IfceRef0070`, `IfceRef0071`, `IfceRef0076`, `IfceRef0077`, `IfceRef0080`, `IfceRef0081`, `IfceRef0082`, `IfceRef0084`, `IfceRef0086`, `IfceRef0088`, `IfceRef0127`, `IfceRef0130`, `IfceRef0131`, `IfceRef0134`, `IfceRef0136`, `IfceRef0137`, `IfceRef0138`, `IfceRef0139`, `IfceRef0146`, `IfceRef0184`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新判定、输入栈或场景层接口编译，未核实的设置与回放入口保持关闭。不得以绑定检查替代练习和回放实机验收。

## 2026-12-17 1.5 进谱闪退修复

1.5 选曲练习 Start 先清旧显示，原赋值返回后按本次实例绑定。ClearUnsubmittedTransfer、OnLoaded 异常、OnCompleted 与 Dispose 只结束当前所有权。暂停重进不补造加载页，官谱、自制练习均测。

## 2026-12-18 免判组首方括号

每次请求由 PrepareModel 同步传出 _skyHeads，OnLoaded 交给相同目标 Install。取消、完成沿 ReleaseModel 清理。无跨请求静态数据，不改原生调用和每帧逻辑。核对裁首、重启及退出。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 SceneFlags, TransitionLayer，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
