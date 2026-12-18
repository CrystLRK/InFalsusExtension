# SpecialScreenRenderGraph.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenRenderGraph.cs`
> SHA256：`0EC4055A762BFB5B2B48132ED1E5DEA2D9DC419C6817D1B063635EDC474704A2`
> 代码行数：157

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0130`, `IfceLookup0131`, `IfceRef0010`, `IfceRef0011`, `IfceRef0252`, `IfceRef0352`, `IfceRef0353`, `IfceRef0354`, `IfceRef0355`, `IfceRef0356`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-18 天空区底色与 SCREEN

自有主相机图在 1.5 也按原序插入公共块，沿用专属双阶段回写和相机身份检查，注销时释放公共块。 复测 PRISM 四档、倒退、切谱和关闭。

1.5 在图注册成功后才按需建立公共块，避免注册失败遗留校验任务。

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

两次 AddPass 返回后通知当前来源已提交。只表示当前相机效果与回写已登记，实际像素需用户核对。

## 2026-12-18 Steam 1.5.0b 五项修订

撤掉临时 TraceSubmitted 调用。效果、回写和公共后处理的原有提交顺序不变。
