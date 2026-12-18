# SpecialScreenResources.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenResources.cs`
> SHA256：`4C393DB0CE254F2604E33507A5D787C1323B25BC7584982DC384DA82D0EEB812`
> 代码行数：522

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0038`, `IfceRef0039`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-18 天空区底色与 SCREEN

PrepareFamilies 按歌取得异步校验，按来源独立加载和 Poll。失败释放本组并汇报，Accepts 阻止失效来源参与互斥。按代注销，原素材只读。 复测 PRISM 四档、倒退、切谱和关闭。

仅有背景时不申请图，材质初始化失败立即释放未交付副本。

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

自制谱先读当代自有图或视频。普通进谱按当前场景和 Track 身份读取已发布的 backgroundObject 主图，再保留原专属组件回退。读取异常仅跳过依赖底图的输出，随帧重试，原版材质与纹理只读。

## 2026-12-18 Steam 1.5.0b 五项修订

移除提交前的临时 TraceMaterial。底图取得、资源代次、参数和关键词设置沿用上轮已验收路径。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 Il2Cppifapp 共用命名空间别名，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
