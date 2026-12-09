# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`21626D17430C8B5AD5816F7B5E4AC167F3AC89B558733B5EE896AD9EC4A6A6DB`
> 代码行数：276

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。取得栈顶输入后，视频自然结束、跳过、出错或超时可继续。等待输入超时、取消及换源只释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。

## 2026-12-08 实机反馈修订

实装 BepInEx 中 GUI.DrawTexture 最终进入不支持的包装器；播放画面改用已有 Canvas 上的 RawImage，保持比例。首次可用影片先展示短红色横幅，再播放。输入租约、影片准备与看门狗、跳过、报错、退出和原音频恢复仍由本请求控制。

## 8adddba 实机修订

本地预选档 MP4 准备后等待原 Boss 横幅完成再播放。原横幅展示期间关闭视频画布，画布仅承担本地视频画面与原有跳过/取消交互。原版结果页重开不插入额外横幅，媒体失败和退出沿既有回收。
