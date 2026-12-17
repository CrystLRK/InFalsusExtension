# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`9AEBDCF54D6EBC663FA515D44DF955657AA23EDBAEBAE443CEBD534E93B01CD2`
> 代码行数：285

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。取得栈顶输入后，视频自然结束、跳过、出错或超时可继续。等待输入超时、取消及换源只释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。

## 2026-12-08 实机反馈修订

实装 BepInEx 中 GUI.DrawTexture 最终进入不支持的包装器；播放画面改用已有 Canvas 上的 RawImage，保持比例。首次可用影片先展示短红色横幅，再播放。输入租约、影片准备与看门狗、跳过、报错、退出和原音频恢复仍由本请求控制。

## 8adddba 实机修订

本地预选档 MP4 准备后等待原 Boss 横幅完成再播放。原横幅展示期间关闭视频画布，画布仅承担本地视频画面与原有跳过/取消交互。原版结果页重开不插入额外横幅，媒体失败和退出沿既有回收。

## 75b00d8 实机修订

已准备的片头等红色入场首帧呈现后开播。首个可用视频帧才显示面板。播放结束、跳过和已开播后的错误把同一横幅交还后续选择，取消或失去来源时释放。准备失败走普通变体。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0003`, `IfceRef0027`, `IfceRef0079`, `IfceRef0089`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。
