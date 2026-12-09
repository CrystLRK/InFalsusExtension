# DifficultyFrameMaterials.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/DifficultyFrameMaterials.cs`
> SHA256：`FB364A002D42A74D5E0E4E0BFE1E7494A2D33AE6CA0E41D381CB4C5F6F32D9AF`
> 代码行数：484

## 当前难度主题色

现行实现只绑定调用方明确给出的原 Sprite / Sprite9Slice。在 C2D 和实际 Renderer 均已发布原贴图后，给该 Renderer 安装自己的属性块。普通界面沿用 8 MiB，单次自制加载可用 41 MiB，八张原素材合计 40.445 MiB。加载准备把读回数据原地换色，不缓存源像素，按 Alpha 和原主题色区编辑，原材质及其余像素沿原版。独立的 TintColor 只写已知控件的局部 RGB，存储当次原色，解除时比对当前 RGB。无额外 GameObject 或全场景扫描。

其余段落为历史记录。

## 1.0.0 四槽作者外观和三页显示

只接受已证原曲包九切徽记或成绩 Sprite、其每槽真实材质与压缩纹理。第一次使用通过独立 RT 回读原非 CPU readable 源，按源 HSV value 归一亮度重映射至目标 RGB，保持源 Alpha。原 C2D 使用私有材质与可复用纹理，阻止共享原材质写入并限制缓存。释放先还引用，随后退役私有资源。首个 GPU 回读及画面需实机验证。

## 2026-12-08 实机反馈修订

选曲和加载页可对已确认用途的 Sprite/Sprite9Slice 材质应用现有受限纹理换色。保留纹理明暗、原 Alpha 和原材质到实例的关系；按源贴图和配置 RGB 复用私有纹理，释放后恢复原材质，原曲包及成绩框保留原有准入。

## 4fc930a 实机反馈修订

仅对调用者明确给出的原生难度材质排队。原版模板与实际 Renderer 使用的 Shader、原贴图同时匹配后，才写该 Renderer 自有的 _MainTex 属性块。按原素材色区重制 RGB，保留其余像素与 Alpha；白底板直接跳过。解绑先清私有块，再释放带引用计数的纹理。源像素和纹理各有独立预算，闲置资源按最近使用时间淘汰。

## 0591d3d 实机反馈修订

选中态和悬停节点从原版实际发布的材质取源。隐藏节点继续等原版提交，发布后读回 Renderer 私有属性块确认拥有的纹理。这一读回也用于判断原版重绑后是否需要重新应用。预算与解除覆盖后的释放顺序沿用。

## c886927 实机修订

加载页文字阴影明确限定为原 DifficultyValueShadow FastText 节点，应用局部 RGB，保持透明度和原始亮度比例，正常文字继续使用原前景。既有独立属性块路径保持。
