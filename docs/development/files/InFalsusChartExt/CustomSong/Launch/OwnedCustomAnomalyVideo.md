# OwnedCustomAnomalyVideo.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedCustomAnomalyVideo.cs`
> SHA256：`485974457AC4382E64F4141AFDBAAC62D6FDE63018B095D6C57CAAA7E729E4C3`
> 代码行数：285

## 1.0.0 自制谱异象片头

独立本地 VideoPlayer，绑定已提交前的自制源场景和镜像租约。只占用栈顶自制输入源。源音频恢复前核对 controller/channel/sound，原画面和原剧情对象独立。取得栈顶输入后，视频自然结束、跳过、出错或超时可继续。等待输入超时、取消及换源只释放。空闲无播放器、视频期间每帧固定 owner/帧状态检查。

## 2026-12-08 实机反馈修订

实装 BepInEx 中 GUI.DrawTexture 最终进入不支持的包装器；播放画面改用已有 Canvas 上的 RawImage，保持比例。首次可用影片先展示短红色横幅，再播放。输入租约、影片准备与看门狗、跳过、报错、退出和原音频恢复仍由本请求控制。

## 8adddba 实机修订

本地预选档 MP4 准备后等待原 Boss 横幅完成再播放。原横幅展示期间关闭视频画布，画布仅承担本地视频画面与原有跳过/取消交互。原版结果页重开不插入额外横幅，媒体失败和退出沿既有回收。

## 75b00d8 实机修订

已准备的片头等红色入场首帧呈现后开播。首个可用视频帧才显示面板。播放结束、跳过和已开播后的错误把同一横幅交还后续选择，取消或失去来源时释放。准备失败走普通变体。
