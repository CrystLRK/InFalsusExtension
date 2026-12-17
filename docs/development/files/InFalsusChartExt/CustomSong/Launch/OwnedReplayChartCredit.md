# OwnedReplayChartCredit.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedReplayChartCredit.cs`
> SHA256：`E0A8D67E84237D9B5EA8479B135B3A12521265C105BFA9FFCED6F7E4087439E7`
> 代码行数：273

## 本轮显示修订

真实重演难度页就绪后，沿同场景的 VideoJacketAnimation 原画师节点制作独占的右侧谱师栏。读取实际选中档的多语言 charter，无值时收起。标签与背景随原界面透明度，文字同一克隆随换档和语言更新。退出清理自有节点、材质和纹理。

## 片头画幅、内嵌音轨与重演界面

真实目标 Start 前按预选档提交右栏文字，再沿同一曲绘动画父层和画师揭示更新。进入可交互状态后按实际难度刷新。

同一个右侧署名栏使用自制谱作者配置或原版分档署名。切换难度重发当前档名字，空值隐藏。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0011`, `IfceRef0035`, `IfceRef0038`, `IfceRef0051`, `IfceRef0108`, `IfceRef0173`, `IfceRef0174`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
