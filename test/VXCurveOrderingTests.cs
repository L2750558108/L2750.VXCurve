using System;
using System.Linq;
using L2750.VXCurve;
using L2750.VXCurve.NXCurvePoints;
using Xunit;
using NXCurve = L2750.VXCurve.VXCurve<double>;

namespace VXCurveTests;

public class VXCurveOrderingTests
{
	static LinearPoint P(double x,double value,int order = 0,bool yields = false)
	{
		return new LinearPoint(x,value)
		{
			EqualXSortIndex = order,
			YieldsSelfX = yields
		};
	}

	[Fact]
	public void AddPoint_OutOfOrder_SortsByX()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(2,20));
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10));

		Assert.Equal(new[]{0d,1d,2d},curve.GetPoints().Select(p => p.GetX()));
		Assert.Equal(new[]{0d,10d,20d},curve.GetPoints().Select(p => p.GetValue()));
	}

	[Fact]
	public void SameXPoints_AreSortedByEqualXSortIndex_AndTiesKeepInsertionOrder()
	{
		var curve = new NXCurve();
		var a = P(1,10,0);
		var b = P(1,20,0);
		var before = P(1,15,-1);
		var after = P(1,25,1);
		var tie = P(1,18,0);

		curve.AddPoint(a);
		curve.AddPoint(b);
		curve.AddPoint(before);
		curve.AddPoint(after);
		curve.AddPoint(tie);

		Assert.Equal(new[]{15d,10d,20d,18d,25d},curve.GetPoints().Select(p => p.GetValue()));
		Assert.Equal(new[]{-1,0,0,0,1},curve.GetPoints().Select(p => p.GetEqualXSortIndex()));
	}

	[Fact]
	public void ChangingSortIndex_ReordersPointInsideSameXGroup()
	{
		var curve = new NXCurve();
		var first = P(1,10);
		var second = P(1,20);
		curve.AddPoint(first);
		curve.AddPoint(second);

		first.SetEqualXSortIndex(1);

		Assert.Same(second,curve.GetPointAt(0));
		Assert.Same(first,curve.GetPointAt(1));
	}

	[Fact]
	public void ChangingX_ReordersPointGlobally()
	{
		var curve = new NXCurve();
		var a = P(1,10);
		var b = P(1,20);
		var c = P(2,30);
		curve.AddPoint(a);
		curve.AddPoint(b);
		curve.AddPoint(c);

		a.SetEqualXSortIndex(1);
		a.SetX(3);

		Assert.Same(b,curve.GetPointAt(0));
		Assert.Same(c,curve.GetPointAt(1));
		Assert.Same(a,curve.GetPointAt(2));
	}

	[Fact]
	public void EqualXBoundaryHelpers_ReturnWholeRawGroup()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10,-1));
		curve.AddPoint(P(1,20,0));
		curve.AddPoint(P(1,30,1));
		curve.AddPoint(P(2,40));

		Assert.Equal(1,curve.GetEqualXPointsBeginIndex(1));
		Assert.Equal(1,curve.GetEqualXPointsBeginIndex(2));
		Assert.Equal(1,curve.GetEqualXPointsBeginIndex(3));
		Assert.Equal(3,curve.GetEqualXPointsEndIndex(1));
		Assert.Equal(3,curve.GetEqualXPointsEndIndex(3));
		Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetEqualXPointsBeginIndex(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetEqualXPointsEndIndex(curve.GetPointCount()));
	}

	[Fact]
	public void NearestEqualXSearch_ReportsWhetherXExactlyMatches()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(1,10,0));
		curve.AddPoint(P(1,20,1));
		curve.AddPoint(P(3,30));

		Assert.Equal((-1,false),curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(0));
		var atOne = curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(1);
		Assert.True(atOne.isAt);
		Assert.InRange(atOne.index,0,1);
		Assert.Equal((1,false),curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(2));
		Assert.Equal((2,true),curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(3));
		Assert.Equal((2,false),curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(4));
		Assert.Equal((-1,false),curve.GetPointIndexAmongNearestEqualXPointsAtOrBefore(double.NaN));
	}

	[Fact]
	public void Clone_CopiesPointsInSameOrder_WithoutSharingPointInstances()
	{
		var curve = new NXCurve(5);
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10,0));
		curve.AddPoint(P(1,20,1));

		var clone = curve.Clone();

		Assert.Equal(5,clone.GetDefaultValue());
		Assert.Equal(curve.GetPoints().Select(p => p.GetX()),clone.GetPoints().Select(p => p.GetX()));
		Assert.Equal(curve.GetPoints().Select(p => p.GetValue()),clone.GetPoints().Select(p => p.GetValue()));
		for(int i = 0;i < curve.GetPointCount();i++)
		{
			Assert.NotSame(curve.GetPointAt(i),clone.GetPointAt(i));
		}

		((LinearPoint)clone.GetPointAt(1)).SetValue(99);
		Assert.Equal(10,curve.GetPointAt(1).GetValue());
		Assert.Equal(99,clone.GetPointAt(1).GetValue());
	}

	[Fact]
	public void CloneWithoutCloningPoints_SharesPointInstances()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));

		var clone = curve.Clone(false);

		Assert.Same(curve.GetPointAt(0),clone.GetPointAt(0));
		((LinearPoint)clone.GetPointAt(0)).SetValue(42);
		Assert.Equal(42,curve.GetPointAt(0).GetValue());
	}

	[Fact]
	public void MergeCurveWithSelf_ClonesAndAppendsEveryPointInStableOrder()
	{
		var curve = new NXCurve();
		curve.AddPoint(P(0,0));
		curve.AddPoint(P(1,10));
		var originalPoints = curve.GetPoints();

		curve.MergeCurve(curve);

		Assert.Equal(4,curve.GetPointCount());
		Assert.Equal(new[]{0d,0d,1d,1d},curve.GetPoints().Select(p => p.GetX()));
		Assert.Equal(new[]{0d,0d,10d,10d},curve.GetPoints().Select(p => p.GetValue()));
		Assert.All(originalPoints,p => Assert.Contains(p,curve.GetPoints()));
		Assert.NotSame(curve.GetPointAt(0),curve.GetPointAt(1));
		Assert.NotSame(curve.GetPointAt(2),curve.GetPointAt(3));
	}

	[Fact]
	public void PointCollectionGuards_RejectInvalidOperations()
	{
		var curve = new NXCurve();
		var point = P(0,0);

		Assert.Throws<ArgumentNullException>(() => curve.AddPoint(null));
		curve.AddPoint(point);
		Assert.Throws<ArgumentException>(() => curve.AddPoint(point));
		Assert.Throws<ArgumentException>(() => curve.RemovePoint(P(1,1)));
		Assert.Throws<ArgumentOutOfRangeException>(() => curve.GetPointAt(-1));
		Assert.Throws<ArgumentOutOfRangeException>(() => curve.RemovePointAt(curve.GetPointCount()));
	}

	[Fact]
	public void SamplingConfigurationGuards_RejectOutOfRangeValues()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new NXCurve.FunctionPoint().SetMetaSamplingCount(1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new EasingPoint().SetMetaSamplingCount(1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new BezierPoint().SetInterpolationCount(0));
	}
}
