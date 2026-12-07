# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`96D39B4DC2F416D797CE424ABC08EAEFFD1F6864AC171BA29BF5043611CEC6AB`
> 代码行数：230

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。视频自然结束、跳过、出错及超时收束后继续，取消及换源仅释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。
