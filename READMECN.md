# L2750.VXCurve

L2750.VXCurve 是一个面向对象设计的通用曲线插值库，可以使用 `double` 类型的 `X` 值为任何类型生成插值，特点是支持为同一条曲线的各个部分使用不同的插值方式，以及支持第一类间断点。

## 安装

```bash
dotnet add package L2750.VXCurve
```

## 快速开始

### 基础 API

为每个点对象指定 `X` 属性和 `Value` 属性，然后进行插值运算。`X` 属性的范围**不**受限制。

点对象会自动按照 `X` 排序，可以乱序插入。

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(2, 10));

double y = curve.GetValue(1); // 5
```

### 为不同区间使用不同插值方式

每个点对象通过覆写点基类提供的虚方法管理从自身 `X` 到下一个点 `X` 之间的区间的插值运算，因此可以在同一条曲线上组合不同类型的点：

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();

// [0, 1)：线性插值
curve.AddPoint(new LinearPoint(0, 0));

// [1, 2)：3 阶贝塞尔曲线插值（使用出控制柄调整曲线形状）
curve.AddPoint(new BezierPoint(1, 10, 0, 0, 0.5, 0));

// [2, 3)：缓动插值（Cubic 缓动，InOut 方向）
curve.AddPoint(new EasingPoint(2, 20, EasingType.Cubic, EasingDirection.InOut));

// [3, +∞)：常值 30
curve.AddPoint(new VXCurve<double>.ValuedPoint(3, 30));

double linear = curve.GetValue(0.5);   // 5
double bezier = curve.GetValue(1.5);   // 贝塞尔段插值
double easing = curve.GetValue(2.5);   // 缓动段插值
double constant = curve.GetValue(4);   // 30
```

在上面的例子中，同一曲线的 `[0, 1)`、`[1, 2)`、`[2, 3)` 和 `[3, +∞)` 分别使用了线性、贝塞尔、缓动和常值插值。

### 间断点

支持同时存在多个具有相同的 `X` 属性的点对象，可用于构造可去间断点或跳跃间断点。多个点的 `X` 属性相等时，将按照 `EqualXSortIndex` 升序排序。

当同一 `X` 位置存在多个点时，将取最右侧且 `YieldsX` 属性为 `false` 的点的值。

还可以通过指定 `EvaluationMode` 计算单侧极限值（左极限或右极限）。

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(1, 10));
curve.AddPoint(new LinearPoint(1, 20) { EqualXSortIndex = 1 }); // X = 1 时将取这个点的值
curve.AddPoint(new LinearPoint(2, 30));

double left = curve.GetValue(1, VXCurve<double>.EvaluationMode.LeftLimit);   // 左极限 10
double normal = curve.GetValue(1);                                           // 20
double right = curve.GetValue(1, VXCurve<double>.EvaluationMode.RightLimit); // 右极限 20

double before = curve.GetValue(0.999); // 约 9.99
double after = curve.GetValue(1.001);  // 约 20.01
```

调整点对象的 `YieldsX` 属性，可改变 `X = 1` 时的插值计算行为：

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve2 = new VXCurve<double>();
curve2.AddPoint(new LinearPoint(0, 0));
curve2.AddPoint(new LinearPoint(1, 5));
curve2.AddPoint(new LinearPoint(1, 10)); // X = 1 时将取这个点的值
curve2.AddPoint(new LinearPoint(1, 20) { EqualXSortIndex = 1, YieldsX = true }); // 由于 YieldsX = true，X = 1 时将不会取这个点的值
curve2.AddPoint(new LinearPoint(2, 30));

double left2 = curve2.GetValue(1, VXCurve<double>.EvaluationMode.LeftLimit);   // 左极限 5
double normal2 = curve2.GetValue(1);                                            // 10
double right2 = curve2.GetValue(1, VXCurve<double>.EvaluationMode.RightLimit);  // 右极限 20
```

## 详述

此库提供的所有类型都在 `L2750.VXCurve` 命名空间下。核心类型是 `VXCurve<TValue>`，`TValue` 是想要生成插值的类型。

可以向其中添加派生自 `VXCurve<TValue>.VXPoint` 类型的点。加入的点对象会自动按其 `X`（double）属性非递减排序；如果两个点的 `X` 属性相等，则按其 `EqualXSortIndex` 属性递增排序。

每个点对象通过覆写 `VXCurve<TValue>.VXPoint` 的 `GetValue(double x, VXPoint nextPoint)` 虚方法，管理从该点对象的 `X` 属性到下一个点对象的 `X` 属性之间的范围。处于 `VXCurve<TValue>` 第一个位置上的点还通过覆写 `GetValueBeforeFirst(double x)` 额外管理自身 `X` 属性之前的所有范围。

（注意：每个点对象所管理的 `X` 值范围（包括是否包含端点处的 `X` 值）会因点对象的 `YieldsX` 属性或求值时使用的 `EvaluationMode` 而有所不同，详见属性文档。）

此库还提供一些预制的 `VXCurve<TValue>.VXPoint` 插值对象实现：

- 对于所有类型，提供：
  - `ValuedPoint`：始终返回常量
  - `FunctionPoint`：设置插值委托
- 对于 `double` 类型，提供（在 `L2750.VXCurve.NXCurvePoints` 中）：
  - `LinearPoint`：线性插值
  - `BezierPoint`：3 阶 Bezier 曲线插值
  - `EasingPoint`：easings.net 中的 30 种缓动插值
