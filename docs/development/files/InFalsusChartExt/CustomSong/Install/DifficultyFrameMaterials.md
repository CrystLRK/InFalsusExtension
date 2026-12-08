# DifficultyFrameMaterials.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/DifficultyFrameMaterials.cs`
> SHA256：`D60FC4A46A1C47D22AA062613E148895AE267C1D7FBD094F95C7A192DA42E44F`
> 代码行数：234

## 1.0.0 四槽作者外观和三页显示

只接受已证原曲包九切徽记或成绩 Sprite、其每槽真实材质与压缩纹理。第一次使用通过独立 RT 回读原非 CPU readable 源，按源 HSV value 归一亮度重映射至目标 RGB，保持源 Alpha。原 C2D 使用私有材质与可复用纹理，阻止共享原材质写入并限制缓存。释放先还引用，随后退役私有资源。首个 GPU 回读及画面需实机验证。
