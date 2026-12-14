# BombJudgeRuntime.cs

> 源码：`InFalsusChartExt/Features/Bomb/BombJudgeRuntime.cs`
> SHA256：`8D70FB3577DBE06BC6B900C9A15AA0C962437CF985B3522B91C7AFFCB655509C`
> 代码行数：564

## 2026-12-13 HUD、自由地键和自动游玩

自由地雷以本次与上次覆盖轨位集差识别新按下。旧地雷仍沿用整体按住状态。

## 2026-12-14 本轮变更与验证

AfterNativeJudge 建活动项前跳过本局无轨 Bomb，交由 OutsideGround 结算。验证同刻真轨按下不会触发界外地雷。
