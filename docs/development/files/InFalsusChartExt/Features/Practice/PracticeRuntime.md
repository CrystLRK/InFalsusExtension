# PracticeRuntime.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRuntime.cs`
> SHA256：`B4358ECFA18922B722CFB118BB3816CB754CAD6C59ED5C7A72E0820FF3AC9258`
> 代码行数：357

实际选曲 Practice 按钮按现有节流提供自制或原曲访问。共用独立访问发布负责准备曲谱和音频、取得原选曲输入租约、调用访视工厂及失败清理。自制回放继续使用原 TryOpenSelectedChart 签名。原曲是按钮专用的新捕获类型；正式起曲与正式成绩保持其原有所有权。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放游标、预览表演

只从当前原生练习会话发布预览和已呈现时间。
