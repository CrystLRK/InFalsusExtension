# SkyAreaOpacity.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyAreaOpacity.cs`
> SHA256：`6C46910733454DC6DF45E14E64E2ACDB257517C956558C7F529477C5C17E627C`
> 代码行数：224

地影和方括号各自记录创建时的基础透明度。SkyBlock 在绘制时传入目标组的当前透明度，附层只把自己的透明度乘上该数值。每个实例只写自己持有的材质，绑定改变时停止写入。回到全不透明时恢复自身基准。SkyArea 本体由自己的网格在最终画面输出处调透明度。该文件没有颜色事件、组成员选择、速度、角度或判定逻辑。

## 2026-12-08 分组透明度

普通本体用同代 D3D11 最终透明度通道。原生画面副本复制本体当前材质输入，再从副本属性块设置末端透明度。地影和括号只按当前颜色的 Alpha 写副本属性块，自有网格附层按自身材质基准重算。绑定失败由画面所有者整件回退，保留原颜色与判定。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `SkyAreaOpacity`。天空透明度保留 D3D11 和输出材质检查。

- `assets/Mods/InFalsusChartExt/ifce-sky-opacity.bundle`，SHA256 `0B3214461B79BA590C3F23587CFFBC6F44DBEB8D858D523192AC567A72A2FAB1`，0 行。
