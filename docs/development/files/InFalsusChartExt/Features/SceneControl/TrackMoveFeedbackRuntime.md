# TrackMoveFeedbackRuntime.cs

> 源码：`InFalsusChartExt/Features/SceneControl/TrackMoveFeedbackRuntime.cs`
> SHA256：`939200D21B769E15E27ED3DA6571898BBF6A60AD7EB82BBB974622F3AA0406F5`
> 代码行数：609

## 2026-12-18 TRACKMOVE 反馈跟随

1.5 自制谱由 TrackMoveRuntime 在 Apply 后发布当前代次和判定面。原游标、残影和箭头的父级不同，只对前两者做独立绘制。CursorPoint 供当帧天空区取色。ChartExtMod.LateTick 核对会话与相机，读取动画后的姿态。只变换显示，保留原输入、动画和判定池。

Plane 从轨道判定线取得法向、基准及各轨高度。Projection 把判定根的屏幕坐标还原到带原世界 Y 偏移的平面，减去 0.075 后围绕判定线变换，再加回偏移。按各自的相机深度换算透视比例，正文、爆光和早晚反馈保留屏幕朝向、相对动画和原 UI 深度。未知高度、无效投影及近裁面异常交还原图。

Session 按轨道、谱、代次和帧管理。最多识别容器 128 个直属项，缓存实际 JudgementText，按活动项准备单材质绘制副本。Group 对全部有效通道准备成功后才交接，Part 复用共享网格、材质与属性块，不修改共享资源。回正、回跳、挂起时释放自有显示占用，退场销毁自有节点。原先已隐藏的源不主动开启。

局部验证覆盖 PRISM 第一档 40–55 秒远移、回正、旋转、异常、同帧多反馈与切谱。组件验证不能替代实机的动画时序、实际帧耗和显示验收。

## 2026-12-18 Steam 1.5.0b 五项修订

临时 FeedbackTrace 仅在 Profile 标记、当前自制谱和变换会话有效时从 Session.Draw 观察活跃池，LateUpdate 与 WaitForEndOfFrame 比较 Group/Part 的原图和副本状态。按谱代共用 12 组预算，每组最多连续 3 帧，失配、释放和换池提前结束。异常仅停诊断，保留原显示、判定和输入。复测后撤除。

## 2026-12-18 判定字和界面输入

Session.Draw 按活动判定组留未亮通道位，BeforeRender 复核同帧同归属候选。只在新亮时 Group.Draw 整组准备和提交，失败归还。最多 128 个槽，重入保护，清池、回正清候选，迟到回调只清候选，Dispose 注销。游标仍只在原时点绘制。撤掉 FeedbackTrace。验证迟亮、重复回调、退场和分配。
