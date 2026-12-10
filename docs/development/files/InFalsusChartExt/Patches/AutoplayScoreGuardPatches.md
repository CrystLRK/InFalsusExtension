# AutoplayScoreGuardPatches.cs

> 源码：`InFalsusChartExt/Patches/AutoplayScoreGuardPatches.cs`
> SHA256：`6985AAF599707B24AEBF942F0C8444EB6ABC7AAECC2A7E12AC9845664F361069`
> 代码行数：60

## 2026-12-10 回放修订

原保存入口仅拦作用域匹配当前存档且委托 MethodInfo 属于三个原结果保存回调的请求。原 CoreScene 保存继续透传。
