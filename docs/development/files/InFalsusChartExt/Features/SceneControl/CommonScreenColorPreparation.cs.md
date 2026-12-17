# CommonScreenColorPreparation.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenColorPreparation.cs`
> SHA256：`3B040FFA6506D12829665354A9F9828726DDA0F0178AF5E444C361427C1E5889`
> 代码行数：65

## 职责与复核范围

图片或演出资源处理。核缺资源、原图尺寸和演出结束时的归还，渲染仅用匹配当前管线的资源。旧目录表不授权新管线。

相关类型包括 CommonScreenColorPreparation。

复核入口包括 Luminance, LinearRgb, PrepareLiftGammaGain, PrepareRange, PrepareShadowsMidtonesHighlights, PrepareSplitToning。
