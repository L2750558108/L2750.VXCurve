# L2750.VXCurve

L2750.VXCurve is a general-purpose, object-oriented curve interpolation library. It can generate interpolated values of any type using `double` X values. Its key feature is the ability to use different interpolation methods for different parts of the same curve, and it also supports discontinuities of the first kind.

## Installation

```bash
dotnet add package L2750.VXCurve
```

## Quick Start

### Basic API

Specify the `X` and `Value` properties for each point object, then perform interpolation. The range of the `X` property is **not** restricted.

Point objects are automatically sorted by `X`, so they can be inserted out of order.

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(2, 10));

double y = curve.GetValue(1); // 5
```

### Using Different Interpolation Methods for Different Intervals

Each point object manages the interpolation over the interval from its own `X` to the next point's `X` by overriding the virtual methods provided by the point base class, so different point types can be combined on the same curve:

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();

// [0, 1): linear interpolation
curve.AddPoint(new LinearPoint(0, 0));

// [1, 2): cubic Bezier curve interpolation (use the out handle to adjust the curve shape)
curve.AddPoint(new BezierPoint(1, 10, 0, 0, 0.5, 0));

// [2, 3): easing interpolation (Cubic easing, InOut direction)
curve.AddPoint(new EasingPoint(2, 20, EasingType.Cubic, EasingDirection.InOut));

// [3, +∞): constant value 30
curve.AddPoint(new VXCurve<double>.ValuedPoint(3, 30));

double linear = curve.GetValue(0.5);   // 5
double bezier = curve.GetValue(1.5);   // Bezier segment interpolation
double easing = curve.GetValue(2.5);   // easing segment interpolation
double constant = curve.GetValue(4);   // 30
```

In the example above, the same curve uses linear, Bezier, easing, and constant interpolation on `[0, 1)`, `[1, 2)`, `[2, 3)`, and `[3, +∞)`, respectively.

### Discontinuities

Multiple point objects with the same `X` property are supported, which can be used to construct removable or jump discontinuities. When multiple points have equal `X` properties, they are sorted in ascending order by `EqualXSortIndex`.

When multiple points exist at the same `X` position, the value of the rightmost point whose `YieldsX` property is `false` is used.

You can also specify an `EvaluationMode` to compute one-sided limits (left limit or right limit).

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(1, 10));
curve.AddPoint(new LinearPoint(1, 20) { EqualXSortIndex = 1 }); // The value of this point is used at X = 1
curve.AddPoint(new LinearPoint(2, 30));

double left = curve.GetValue(1, VXCurve<double>.EvaluationMode.LeftLimit);   // left limit 10
double normal = curve.GetValue(1);                                           // 20
double right = curve.GetValue(1, VXCurve<double>.EvaluationMode.RightLimit); // right limit 20

double before = curve.GetValue(0.999); // approximately 9.99
double after = curve.GetValue(1.001);  // approximately 20.01
```

Adjusting a point object's `YieldsX` property changes the interpolation behavior at `X = 1`:

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve2 = new VXCurve<double>();
curve2.AddPoint(new LinearPoint(0, 0));
curve2.AddPoint(new LinearPoint(1, 5));
curve2.AddPoint(new LinearPoint(1, 10)); // The value of this point is used at X = 1
curve2.AddPoint(new LinearPoint(1, 20) { EqualXSortIndex = 1, YieldsX = true }); // Because YieldsX = true, this point's value is not used at X = 1
curve2.AddPoint(new LinearPoint(2, 30));

double left2 = curve2.GetValue(1, VXCurve<double>.EvaluationMode.LeftLimit);   // left limit 5
double normal2 = curve2.GetValue(1);                                            // 10
double right2 = curve2.GetValue(1, VXCurve<double>.EvaluationMode.RightLimit);  // right limit 20
```

## Details

All types provided by this library are in the `L2750.VXCurve` namespace. The core type is `VXCurve<TValue>`, where `TValue` is the type of value you want to interpolate.

You can add points derived from `VXCurve<TValue>.VXPoint`. Added point objects are automatically sorted in non-decreasing order by their `X` (double) property; if two points have equal `X` properties, they are sorted in ascending order by their `EqualXSortIndex` property.

Each point object manages the range from its own `X` property to the next point object's `X` property by overriding the virtual method `GetValue(double x, VXPoint nextPoint)` of `VXCurve<TValue>.VXPoint`. The point at the first position of the `VXCurve<TValue>` also manages all values before its own `X` property by overriding `GetValueBeforeFirst(double x)`.

(Note: The range of `X` values managed by each point object (including whether the `X` value at an endpoint is included) varies depending on the point object's `YieldsX` property or the `EvaluationMode` used during evaluation. See the property documentation for details.)

The library also provides several ready-made `VXCurve<TValue>.VXPoint` interpolation implementations:

- For all types:
  - `ValuedPoint`: always returns a constant
  - `FunctionPoint`: sets an interpolation delegate
- For `double` (in `L2750.VXCurve.NXCurvePoints`):
  - `LinearPoint`: linear interpolation
  - `BezierPoint`: cubic Bezier curve interpolation
  - `EasingPoint`: 30 easing interpolations from easings.net
