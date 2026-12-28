# L2750.VXCurve

L2750.VXCurve is a general-purpose, object-oriented curve interpolation library. It can generate interpolated values of any type using `double` X values, and its key feature is the ability to use different interpolation methods for different parts of the same curve.

All types provided by this library are in the `L2750.VXCurve` namespace. The core type is `VXCurve<TValue>`, where `TValue` is the type of value you want to interpolate. You can add points derived from `VXCurve<TValue>.VXPoint` to it; added point objects are automatically sorted in non-decreasing order by their `X` (`double`) property (if two points have the same `X`, they are sorted in ascending order by their `EqualXSortIndex` property). Each point object manages the range from its own `X` property to the next point object's `X` property by overriding the virtual `GetValue(double x, VXPoint nextPoint)` method of `VXCurve<TValue>.VXPoint`. The point at the first position of the `VXCurve<TValue>` also manages the range before its own `X` property by overriding `GetValueBeforeFirst(double x)`.

(Note: The exact X range managed by each point object varies depending on its `YieldsX` property or the `EvaluationMode` used for evaluation; see the property documentation for details.)

The library also provides several ready-made `VXCurve<TValue>.VXPoint` implementations:

- For all types:
  - `ValuedPoint`: always returns a constant
  - `FunctionPoint`: uses a configurable evaluation delegate
- For `double` (in `L2750.VXCurve.NXCurvePoints`):
  - `LinearPoint`: linear interpolation
  - `BezierPoint`: cubic Bezier curve interpolation
  - `EasingPoint`: 30 easing functions from easings.net

## Installation

```bash
dotnet add package L2750.VXCurve
```

## Usage

```csharp
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;

var curve = new VXCurve<double>();
curve.AddPoint(new LinearPoint(0, 0));
curve.AddPoint(new LinearPoint(1, 10));

double y = curve.GetValue(0.5); // 5
```
