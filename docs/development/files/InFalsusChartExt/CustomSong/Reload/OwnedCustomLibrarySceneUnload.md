# OwnedCustomLibrarySceneUnload.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibrarySceneUnload.cs`
> SHA256：`7132F2F9B68205109A21D9D22330F5DACB1D0275F472EA4D7DDBF34FF5A4021D`
> 代码行数：119

## 职责与生命周期

完整复制注册场景卸载的准入/调度/登记/完成清理。状态Prepared/DispatchAttempted/Pending/Succeeded/Failed/Unresolved；构造失败不等价提交，未知原生派发及owner变更拒绝盲恢复。独立Addressables.UnloadSceneAsync(scene,false)保留本次operation，终态按原_sdA清slot→移在途→成功移注册，最后Release一次；失败保留注册及原异常，未结束不释放。所有者按manager/containers/scene handle比对，不曲名特判；常数Tick/单operation有界。依据0314原生_RdA/_sdA全文；包装器参数/返回已核。模拟失败验证及真实Unity验收待完成。

回退：214732b源码前像/backups/hotreload_scene_operations_20261130；旧版含已知重载失败，不标安全稳定。

参数独立复核：原_RdA调用0x181E71CC0三参重载，第二参数1对应UnloadAllEmbeddedSceneObjects，不能使用省略卸载选项的二参重载。当前复制体显式保留此选项，仅autoReleaseHandle=false按自有终态观察/单次归还实现所有权适配。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0090`, `IfceRef0091`, `IfceRef0092`, `IfceRef0093`, `IfceRef0094`, `IfceRef0219`, `IfceRef0220`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
