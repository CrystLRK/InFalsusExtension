# ScreenMaterialBlit.cs

> 源码：`InFalsusChartExt/Features/SceneControl/ScreenMaterialBlit.cs`
> SHA256：`E6EF7D9743F0817288928FC32526131A87D32566A386D5BEEF801B4354194881`
> 代码行数：68

## 职责与复核范围

图片或演出资源处理。核缺资源、原图尺寸和演出结束时的归还，渲染仅用匹配当前管线的资源。旧目录表不授权新管线。

相关类型包括 ScreenMaterialBlit。

复核入口包括 Bind, Add。

## 2026-12-18 天空区底色与 SCREEN

新版只绑定本机 b__20_0 的材料绘制回调。旧版使用 b__21_0。构造时唯一性检查，图内只提交自有参数和读写声明。 复测 PRISM 四档、倒退、切谱和关闭。
