# PracticeNativeTarget.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeTarget.cs`
> SHA256：`37246D62D19435BEDAFAE3C1E0C521965603F5892136480EC9BFB8BF76AB58EF`
> 代码行数：201

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-13 跨侧键初始化

自制练习模型安装后检查本局跨侧键已恢复，失败由原练习加载流程收束。区间筛选仍先于编译，未改普通谱。

## 2026-12-13 启动立绘、时间组和连续渲染

按练习本次镜像装载，仅自制模型入作用域。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0009`, `IfceRef0034`, `IfceRef0056`, `IfceRef0057`, `IfceRef0064`, `IfceRef0065`, `IfceRef0069`, `IfceRef0070`, `IfceRef0071`, `IfceRef0073`, `IfceRef0088`, `IfceRef0116`, `IfceRef0117`, `IfceRef0118`, `IfceRef0128`, `IfceRef0318`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-14 自制评级

ArmNormalRecording 在真正开启普通自制局时申请新的单局身份，和练习录制隔离。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。

## 2026-12-18 免判组首方括号

PrepareModel 在自制谱独立实例 RetainRange 前计算 DecorationHeads，Install 只把本次结果传给 PreparedCustomChartState。官方谱和完整谱不产生裁切记录。按音符线性预处理，无每帧增量。核对裁首及跨作者接缝。
