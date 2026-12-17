# StaticPortraitRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Portrait/StaticPortraitRuntime.cs`
> SHA256：`866DF2428F4881A5328B2522A6D1B4BDD52879F5468B9725C5B05DE8E178DFBC`
> 代码行数：586

## 2026-12-13 静态立绘导出与替换

匹配 GameAssembly 与 metadata 后监听场景。OnLoaded 验证唯一 HubScene 并准备共享 portraits 目录。ScenePortraits.Bind 先按四容器角色编号、父子关系、主体节点、材质名和 Shader 收集 _MainTex，忽略冲突和非主体。已知基准的改图只解码一次，Apply 为有效节点各建私有模板，经 _irA 交给 C2D，保留遮罩与发光。Decode 复用 ScreenImageDecode 的注入入口。每边 4096，累计 83,886,080 像素，五张原尺寸全改约 224 MiB。未变原图不解码。Advance 先显示一帧英文进度，再逐张 Blit、ReadPixels 和复制 RGBA，finally 恢复 active 与 sRGBWrite 并释放临时资源。只让托管编码任务持有像素，未完成不阻塞等待。主线程发布后，缺基准的已有图重新检查并复核节点再绑定。60 秒、退出、卸载或换代时取消，废弃迟到输出，Binding.Restore 归还原引用再销毁私有资源。闲置不扫磁盘。测试覆盖四槽复用、原图回退、缺图、迁移、取消重进和故障清理。

## 2026-12-13 启动立绘、时间组和连续渲染

Install 后 Tick 逐项获取 GameObject 主体材质并后台编码。失败跳过保留文件，超时或卸载释放句柄。Hub 只应用、离开恢复。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `StaticPortraitRuntime`。安装时缓存游戏和元数据指纹，以斜杠连接。启动导出与切场景读取共用同一来源标识，退出清空，不用配置名判断用户图片。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0009`, `IfceRef0035`, `IfceRef0038`, `IfceRef0039`, `IfceRef0041`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
