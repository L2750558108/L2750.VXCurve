using System;
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;
using Xunit;
using NXCurve = L2750.VXCurve.VXCurve<double>;

namespace VXCurveTests;

public class VXCurveEvaluationTests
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

	static NXCurve CurveWithJump(bool lastYields = false)
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10,0));
		curve.AddPoint(P(1,20,1,lastYields));
		curve.AddPoint(P(2,30));
		return curve;
	}

	static void AssertClose(double expected,double actual)
	{
		Assert.InRange(actual,expected - Eps,expected + Eps);
	}

	[Fact]
	public void EmptyCurve_ReturnsDefaultValue()
	{
		var curve = new NXCurve(7.5);

		Assert.Equal(7.5,curve.GetValue(0));
		Assert.Equal(7.5,curve.GetValue(10,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(7.5,curve.GetValue(10,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void LinearInterpolation_BetweenDistinctXValues_UsesSlope()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(2,10));

		AssertClose(5,curve.GetValue(1));
		AssertClose(5,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(5,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void BeforeFirstAndAfterLast_UseConstantEndpointValues()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(1,10));
		curve.AddPoint(P(3,30));

		Assert.Equal(10,curve.GetValue(0));
		Assert.Equal(10,curve.GetValue(-100,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(30,curve.GetValue(4));
		Assert.Equal(30,curve.GetValue(100,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void TwoPointJump_LeftNormalAndRightModesChooseExpectedPoints()
	{
		var curve = CurveWithJump();

		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));

		Assert.Equal(0,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(2,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(2,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.rightLimit));

		AssertClose(9.99,curve.GetValue(0.999));
		AssertClose(20.01,curve.GetValue(1.001));
	}

	[Fact]
	public void LastPointWithYieldsSelfX_MakesNormalDifferFromRightLimit()
	{
		var curve = CurveWithJump(lastYields:true);

		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));

		Assert.Equal(0,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(1,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(2,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void PointsWithYieldsSelfX_ChooseRightmostPointWithoutYieldsSelfXForNormal()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		var left = P(1,10,0);
		var middle = P(1,15,1);
		var right = P(1,20,2,true);
		curve.AddPoint(left);
		curve.AddPoint(middle);
		curve.AddPoint(right);
		curve.AddPoint(P(2,30));

		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(15,curve.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));
		Assert.Equal(2,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.normal));
	}

	[Fact]
	public void AllPointsWithYieldsSelfXInInteriorGroup_NormalFallsBackToPreviousPoint()
	{
		var curve = new NXCurve();
		var previous = P(0,0);
		var firstOfGroup = P(1,10,0,true);
		var lastOfGroup = P(1,20,1,true);
		curve.AddPoint(previous);
		curve.AddPoint(firstOfGroup);
		curve.AddPoint(lastOfGroup);
		curve.AddPoint(P(2,30));

		Assert.Equal(0,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(0,curve.GetPointIndexOwnsXOfPointAt(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(0,curve.GetPointIndexOwnsXOfPointAt(2,NXCurve.EvaluationMode.normal));

		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void AllPointsWithYieldsSelfXInFirstGroup_FallsBackBeforeFirstOrToRightLimit()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(1,10,0,true));
		curve.AddPoint(P(1,20,1,true));
		curve.AddPoint(P(2,30));

		Assert.Equal(-1,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(-1,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.normal));
		Assert.Equal(1,curve.GetPointIndexOwns(1,NXCurve.EvaluationMode.rightLimit));
		Assert.Equal(-1,curve.GetPointIndexOwnsXOfPointAt(1));

		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.leftLimit));
		AssertClose(10,curve.GetValue(1,NXCurve.EvaluationMode.normal));
		AssertClose(20,curve.GetValue(1,NXCurve.EvaluationMode.rightLimit));
	}

	[Fact]
	public void AllPointsWithYieldsSelfXInLastGroup_NormalUsesPreviousSegmentAndRightUsesLastPoint()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(2,10,0,true));
		curve.AddPoint(P(2,20,1,true));

		Assert.Equal(0,curve.GetPointIndexOwns(2,NXCurve.EvaluationMode.leftLimit));
		Assert.Equal(0,curve.GetPointIndexOwns(2,NXCurve.EvaluationMode.normal));
		Assert.Equal(2,curve.GetPointIndexOwns(2,NXCurve.EvaluationMode.rightLimit));

		AssertClose(10,curve.GetValue(2,NXCurve.EvaluationMode.leftLimit));
		AssertClose(10,curve.GetValue(2,NXCurve.EvaluationMode.normal));
		AssertClose(20,curve.GetValue(2,NXCurve.EvaluationMode.rightLimit));
		AssertClose(20,curve.GetValue(3,NXCurve.EvaluationMode.normal));
	}

	[Fact]
	public void ExactXEquality_DoesNotMergeNearbyButDistinctPoints()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10));
		curve.AddPoint(P(1 + 1e-6,20));
		curve.AddPoint(P(2,30));

		Assert.Equal(1,curve.GetPointIndexOwns(1));
		Assert.Equal(2,curve.GetPointIndexOwns(1 + 1e-6));
		AssertClose(10,curve.GetValue(1));
		AssertClose(20,curve.GetValue(1 + 1e-6));
		Assert.InRange(curve.GetValue(1 + 5e-7),14.999999,15.000001);
	}

	[Fact]
	public void SineEasingPoint_EvaluatesCurveBetweenKeys()
	{
		var curve = new NXCurve();
		curve.AddPoint(new EasingPoint(0,0,EasingPoint.EasingType.sine,EasingPoint.EasingDirection.nIn));
		curve.AddPoint(P(2,10));

		var expected = (1 - Math.Cos(Math.PI / 4)) * 10;
		AssertClose(expected,curve.GetValue(1));
	}

	[Fact]
	public void BezierPoints_InterpolateAlongSampledCurve()
	{
		var first = new BezierPoint(0,0,0,0,1,0,16);
		var second = new BezierPoint(2,4,-1,0,0,0,16);
		var curve = new NXCurve();
		curve.AddPoint(first);
		curve.AddPoint(second);

		AssertClose(0,curve.GetValue(0));
		AssertClose(4,curve.GetValue(2));
		AssertClose(2,curve.GetValue(1));
	}

	[Fact]
	public void ZeroWidthLinearAndEasingSegments_ReturnCurrentPointValue()
	{
		var linear = new LinearPoint(1,10);
		var eased = new EasingPoint(1,15,EasingPoint.EasingType.quad,EasingPoint.EasingDirection.nIn);
		var next = P(1,99);

		Assert.Equal(10,linear.GetValue(1,next));
		Assert.Equal(15,eased.GetValue(1,next));
	}

	[Fact]
	public void FunctionPoint_UsesSeparateBeforeFirstAndSegmentEvaluators()
	{
		var point = new NXCurve.FunctionPoint(
			2,
			(x,next) => x * 2,
			x => x - 5
		);
		var curve = new NXCurve();
		curve.AddPoint(point);
		curve.AddPoint(P(4,8));

		Assert.Equal(-4,curve.GetValue(1));
		Assert.Equal(4,curve.GetValue(2));
		Assert.Equal(6,curve.GetValue(3));
	}
}
