# DifficultyFrameMaterials.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/DifficultyFrameMaterials.cs`
> SHA256：`06DA8FEFD4A3207E081A307ED0A2085A30A9CC1DF391BB93544BC15F99485BD4`
> 代码行数：400

## 1.0.0 四槽作者外观和三页显示

只接受已证原曲包九切徽记或成绩 Sprite、其每槽真实材质与压缩纹理。第一次使用通过独立 RT 回读原非 CPU readable 源，按源 HSV value 归一亮度重映射至目标 RGB，保持源 Alpha。原 C2D 使用私有材质与可复用纹理，阻止共享原材质写入并限制缓存。释放先还引用，随后退役私有资源。首个 GPU 回读及画面需实机验证。

## 2026-12-08 实机反馈修订

选曲和加载页可对已确认用途的 Sprite/Sprite9Slice 材质应用现有受限纹理换色。保留纹理明暗、原 Alpha 和原材质到实例的关系；按源贴图和配置 RGB 复用私有纹理，释放后恢复原材质，原曲包及成绩框保留原有准入。

## 4fc930a 实机反馈修订

仅对调用者明确给出的原生难度材质排队。原版模板与实际 Renderer 使用的 Shader、原贴图同时匹配后，才写该 Renderer 自有的 _MainTex 属性块。按原素材色区重制 RGB，保留其余像素与 Alpha；白底板直接跳过。解绑先清私有块，再释放带引用计数的纹理。源像素和纹理各有独立预算，闲置资源按最近使用时间淘汰。
