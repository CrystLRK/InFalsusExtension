# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`C393573C57753928917064E0F93AA5D43E106F7B724842467236B7A44D214A2F`
> 代码行数：284

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。取得栈顶输入后，视频自然结束、跳过、出错或超时可继续。等待输入超时、取消及换源只释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。

## 2026-12-08 实机反馈修订

实装 BepInEx 中 GUI.DrawTexture 最终进入不支持的包装器；播放画面改用已有 Canvas 上的 RawImage，保持比例。首次可用影片先展示短红色横幅，再播放。输入租约、影片准备与看门狗、跳过、报错、退出和原音频恢复仍由本请求控制。
