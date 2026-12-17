# BackgroundSkin.cs

> 源码：`InFalsusChartExt/Features/Background/BackgroundSkin.cs`
> SHA256：`866D4DC54127C561CED1FAA3ED897F89E76B07A7F1F2729C3B4D2C4C1FE2E8A9`
> 代码行数：1211

按显式背景素材自动加载。原素材查询、渲染路径、重载与释放继续使用现有生命周期。

PNG 与局内 MP4 共用等比铺满、顶部对齐。视频在独立材质和有效首帧准备好后发布，重载和退场先恢复画幅与材质。

## 2026-12-10 回放定位与 SETCOLOR

暴露已归属当前谱面的解码器供回放定位取得相位。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0038`, `IfceRef0039`, `IfceRef0107`, `IfceRef0246`, `IfceRef0247`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
