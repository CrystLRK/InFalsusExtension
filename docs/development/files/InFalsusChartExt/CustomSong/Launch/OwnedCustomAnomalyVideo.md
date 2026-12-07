# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`7565A97A03818BD4E43F8CB3C1EBC1B31A890B3E1CE733EFB11D779DECBBF189`
> 代码行数：231

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。取得栈顶输入后，视频自然结束、跳过、出错或超时可继续。等待输入超时、取消及换源只释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。
