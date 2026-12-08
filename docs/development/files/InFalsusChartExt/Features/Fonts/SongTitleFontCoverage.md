# SongTitleFontCoverage.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontCoverage.cs
> SHA256：7EA71CF30781EB413F465182CE437287BE821C9CCC889B3077685A460E60F01C
> 代码行数：66

从 Unity Player 自带的 HarfBuzz 获取目标字体的 Unicode 映射。使用只读固定缓冲，按反序释放 HB 临时对象及本次 DLL 引用。只在已发布自制曲的标题绑定发现未缓存字体时读取。无 UI、渲染、协议或共享原生写入。
