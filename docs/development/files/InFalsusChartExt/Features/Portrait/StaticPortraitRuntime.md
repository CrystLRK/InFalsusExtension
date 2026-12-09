# StaticPortraitRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Portrait/StaticPortraitRuntime.cs`
> SHA256：`204E55465C52E50C5B339E152AFC159BA0F2DF1F03645053B611BC227E83AC4A`
> 代码行数：356

## 1.0.0 本机静态人物立绘

按已验证的 Steam GameAssembly 和 metadata 摘要启用 HubScene / CharacterSelectLayer 静态立绘。按 scene.handle 和真实 C2D 节点约束，替换主界面及中心/左右选角槽的私有主体材质。读取插件共享根 portraits 下 Nia、Mei、Ayame、Iris、Story 的各自 8 位 RGBA PNG。文件有 8 MiB 上限，单边 ≤2048，同场景累计 ≤8 Mi 像素。同一角色纹理在当前 Hub 的显示实例间共用，保持原角色、C2D 父节点、材质模板、遮罩与独立特效。原生 C2D 自有派生从私有材质生成，释放先按对象归属交还引用，再销毁私有材质和纹理。无逐帧路径；缺项、版本不符与坏 PNG 保留原呈现。测试见外置第9项验收流程。

## 8adddba 实机修订

Nia 等原静态立绘 PNG 复用现有 Unity 注入解码入口，固定托管 PNG 并通过 ManagedSpanWrapper 同步上传，绕开当前 IL2CPP 缺失的封送成员。原输入目录、预算、材质实例归属与退场清理保持。
