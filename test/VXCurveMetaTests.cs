using System;
using System.Collections.Generic;
using System.Linq;
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;
using Xunit;
using NXCurve = L2750.VXCurve.VXCurve<double>;

namespace VXCurveTests;

public class VXCurveMetaTests
{
	const double Eps = 1e-9;

	static LinearPoint P(double x,double value,int order = 0,bool yields = false)
	{
		return new LinearPoint(x,value)
		{
			EqualXSortIndex = order,
			YieldsSelfX = yields
		};
	}

	static void AssertClose(double expected,double actual)
	{
		Assert.InRange(actual,expected - Eps,expected + Eps);
	}

	[Fact]
	public void GetMetaCurve_EmptyCurve_ReturnsEmptyCurveWithDefaultValue()
	{
		var curve = new NXCurve(3.5);

		var meta = curve.GetMetaCurve(-10,10);

		Assert.Equal(0,meta.GetPointCount());
		Assert.Equal(3.5,meta.GetDefaultValue());
	}

	[Fact]
	public void GetMetaCurve_IncludesEachSegmentEnd_AndKeepsVerticalPathOrdered()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10,0));
		curve.AddPoint(P(1,20,1));
		curve.AddPoint(P(2,30));

		var meta = curve.GetMetaCurve();

		Assert.Equal(8,meta.GetPointCount());
		Assert.Equal(new[]{0d,0d,1d,1d,1d,1d,2d,2d},meta.GetPoints().Select(p => p.GetX()));
		Assert.Equal(new[]{0d,0d,10d,10d,20d,20d,30d,30d},meta.GetPoints().Select(p => p.GetValue()));

		AssertClose(10,meta.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(20,meta.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(20,meta.GetValue(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void GetMetaCurve_ForValuedStep_PreservesDifferentValuesOnBothSidesOfKey()
	{
		var curve = new NXCurve();
		curve.AddPoint(new NXCurve.ValuedPoint(0,0));
		curve.AddPoint(new NXCurve.ValuedPoint(1,10));

		var meta = curve.GetMetaCurve();

		Assert.Equal(new[]{0d,0d,1d,1d},meta.GetPoints().Select(p => p.GetX()));
		Assert.Equal(new[]{0d,0d,0d,10d},meta.GetPoints().Select(p => p.GetValue()));
		Assert.Equal(0,meta.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(10,meta.GetValue(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(10,meta.GetValue(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void GetMetaCurve_FunctionPointWithNextPoint_UsesSamplingAndDoesNotThrow()
	{
		var function = new NXCurve.FunctionPoint(0,(x,next) => x,x => x - 1);
		function.SetMetaSamplingCount(5);
		var curve = new NXCurve();
		curve.AddPoint(function);
		curve.AddPoint(P(1,1));

		var meta = curve.GetMetaCurve();

		Assert.Equal(7,meta.GetPointCount());
		Assert.Equal(new[]{0d,0d,0.25d,0.5d,0.75d,1d,1d},meta.GetPoints().Select(p => p.GetX()).ToArray());
		Assert.Equal(new[]{0d,0d,0.25d,0.5d,0.75d,1d,1d},meta.GetPoints().Select(p => p.GetValue()).ToArray());
		AssertClose(0.5,meta.GetValue(0.5));
	}

	[Fact]
	public void GetMetaCurve_FunctionPointBeforeFirst_SamplesRequestedRange()
	{
		var function = new NXCurve.FunctionPoint(2,(x,next) => x * 2,x => x * 3);
		function.SetMetaSamplingCount(4);
		var curve = new NXCurve();
		curve.AddPoint(function);

		var meta = curve.GetMetaCurve(virtualLastX:0);

		Assert.Equal(5,meta.GetPointCount());
		var expectedX = new[]{0d,2d / 3d,4d / 3d,2d,2d};
		var expectedY = new[]{0d,2d,4d,4d,4d};
		for(int i = 0;i < expectedX.Length;i++)
		{
			AssertClose(expectedX[i],meta.GetPointAt(i).GetX());
			AssertClose(expectedY[i],meta.GetPointAt(i).GetValue());
		}
	}

	[Fact]
	public void GetMetaCurve_FiniteVirtualBounds_ClampToCurveEndsAndValidate()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(1,5));

		var meta = curve.GetMetaCurve(virtualLastX:-1,virtualNextX:3);

		Assert.Equal(new[]{-1d,1d,1d,3d},meta.GetPoints().Select(p => p.GetX()));
		Assert.All(meta.GetPoints(),p => Assert.Equal(5,p.GetValue()));

		var clamped = curve.GetMetaCurve(virtualLastX:10,virtualNextX:-5);
		Assert.Equal(4,clamped.GetPointCount());
		Assert.All(clamped.GetPoints(),p => Assert.Equal(1,p.GetX()));
	}

	[Fact]
	public void GetMetaCurve_WithoutVirtualBounds_ContainsOnlyFiniteRealPoints()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10));

		var meta = curve.GetMetaCurve();

		Assert.Equal(new[]{0d,0d,1d,1d},meta.GetPoints().Select(p => p.GetX()));
		Assert.All(meta.GetPoints(),p => Assert.True(double.IsFinite(p.GetX())));
		Assert.All(meta.GetPoints(),p => Assert.True(double.IsFinite(p.GetValue())));
	}

	[Fact]
	public void BezierPoint_ZeroWidthMeta_PreservesOrderedIntermediateSamples()
	{
		var first = new BezierPoint(1,0,0,0,0,0,4);
		var second = P(1,10);

		var meta = first.GetMetaCurve(second);

		Assert.Equal(5,meta.GetPointCount());
		Assert.All(meta.GetPoints(),p => Assert.Equal(1,p.GetX()));
		AssertClose(0,meta.GetPointAt(0).GetValue());
		AssertClose(10,meta.GetPointAt(meta.GetPointCount() - 1).GetValue());
		var values = meta.GetPoints().Select(p => p.GetValue()).ToArray();
		Assert.True(values.Zip(values.Skip(1),(a,b) => b >= a).All(increasing => increasing));
		Assert.Contains(values,v => v > 0 && v < 10);
	}

	[Fact]
	public void EasingPoint_MetaCurve_HasSampledInteriorAndOwnEndpointValues()
	{
		var easing = new EasingPoint(0,0,EasingPoint.EasingType.sine,EasingPoint.EasingDirection.nIn);
		easing.SetMetaSamplingCount(5);
		var next = P(2,10);
		var curve = new NXCurve();
		curve.AddPoint(easing);
		curve.AddPoint(next);

		var meta = curve.GetMetaCurve();

		Assert.Equal(7,meta.GetPointCount());
		Assert.Equal(0,meta.GetPointAt(0).GetValue());
		Assert.Equal(10,meta.GetPointAt(meta.GetPointCount() - 1).GetValue());
		AssertClose((1 - Math.Cos(Math.PI / 4)) * 10,meta.GetValue(1));
	}
}
