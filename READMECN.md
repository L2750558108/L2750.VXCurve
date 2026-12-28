# L2750.VXCurve

L2750.VXCurve 是一个面向对象设计的通用曲线插值库，可以使用 double 类型的 X 值为任何类型生成插值，特点是支持为同一条曲线的各个部分使用不同的插值方式。

此库提供的所有类型都在L2750.VXCurve命名空间下。核心类型是 `VXCurve<TValue>` ，`TValue` 是想要生成插值的类型。可以向其中添加派生自 `VXCurve<TValue>.VXPoint` 类型的点，加入的点对象会自动按其 `X` (double) 属性非递减排序（如果两个点的 `X` 属性相等，按照其 `EqualXSortIndex` 属性递增排序）。每个点对象通过覆写 `VXCurve<TValue>.VXPoint` 的 `GetValue(double x, VXPoint nextPoint)` 虚方法管理从该点对象的 `X` 属性到下一个点对象的 `X` 属性之间的范围，处于 `VXCurve<TValue>` 第一个位置上的点还通过覆写 `GetValueBeforeFirst(double x)` 额外管理所有自身 `X` 属性之前的范围。

（注意：关于每个点对象所管理的 x 值范围，具体细节根据相关点对象的 `YieldsX` 属性或求值时使用的 `EvaluationMode` 有所不同，参见属性文档）

此库还提供一些预制的 `VXCurve<TValue>.VXPoint` 插值对象实现：<br>
&nbsp;&nbsp;对于所有类型，提供<br>
&nbsp;&nbsp;&nbsp;&nbsp;`ValuedPoint`：始终返回常量<br>
&nbsp;&nbsp;&nbsp;&nbsp;`FunctionPoint` ：设置插值委托<br>
&nbsp;&nbsp;对于 `double` 类型，提供（在 `L2750.VXCurve.NXCurvePoints` 中）<br>
&nbsp;&nbsp;&nbsp;&nbsp;`LinearPoint`：线性插值<br>
&nbsp;&nbsp;&nbsp;&nbsp;`BezierPoint`：3 阶 bezier 曲线插值<br>
&nbsp;&nbsp;&nbsp;&nbsp;`EasingPoint` ：easings.net 中的 30 种缓动插值<br>

## 安装

```bash
dotnet add package L2750.VXCurve
```

## 使用

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(1, 10));

double y = curve.GetValue(0.5); // 5
```
