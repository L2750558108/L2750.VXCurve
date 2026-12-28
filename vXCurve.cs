global using NXCurve = L2750.VXCurve.VXCurve<double>;

using System;
using System.Collections.Generic;
using System.Linq;

namespace L2750.VXCurve
{
	/// <summary>
	/// Represents a piecewise curve whose points are ordered by their X coordinates and evaluated using configurable point implementations and evaluation modes.
	/// </summary>
	/// <typeparam name="TValue">The type of value produced by the curve.</typeparam>
	public class VXCurve<TValue> : ICloneable<VXCurve<TValue>>
	{
		/// <summary>
		/// Initializes a new empty curve with the default value of <typeparamref name="TValue"/>.
		/// </summary>
		public VXCurve(){}
		/// <summary>
		/// Initializes a new empty curve with the specified default value.
		/// </summary>
		/// <param name="defaultValue">The default value returned when the curve cannot be evaluated.</param>
		public VXCurve(TValue defaultValue)
		{
			SetDefaultValue(defaultValue);
		}

		/// <summary>
		/// Creates a deep copy of the current curve, cloning all points.
		/// </summary>
		/// <returns>A copy of the current curve.</returns>
		public virtual VXCurve<TValue> Clone()
		{
			return Clone(true);
		}
		/// <summary>
		/// Creates a copy of the current curve.
		/// </summary>
		/// <param name="clonePoint">true to clone each point; false to reuse the original point instances.</param>
		/// <returns>A copy of the current curve.</returns>
		public VXCurve<TValue> Clone(bool clonePoint)
		{
			var clone = new VXCurve<TValue>();
			clone.SetDefaultValue(GetDefaultValue());
			clone.MergeCurve(this,clonePoint);
			return clone;
		}

		/// <summary>
		/// Gets the point at the specified index.
		/// </summary>
		/// <param name="index">The zero-based index of the point to get.</param>
		/// <value>The point at the specified index.</value>
		public VXPoint this[int index]
		{
			get
			{
				return GetPointAt(index);
			}
		}

		/// <summary>
		/// Implicitly converts a single value to an empty curve whose default value is that value.
		/// </summary>
		/// <param name="obj">The object to use as the curve's default value.</param>
		/// <returns>A new curve with the specified default value.</returns>
		public static implicit operator VXCurve<TValue>(TValue obj)
		{
			return new(obj);
		}


		/// <summary>
		/// Specifies how the curve selects the owning point when multiple points share the same X value.
		/// </summary>
		public enum EvaluationMode
		{
			/// <summary>
			/// Selects the rightmost point that does not yield ownership of its X value.
			/// </summary>
			Normal,
			/// <summary>
			/// Selects the point immediately before the group of points with the same X value.
			/// </summary>
			LeftLimit,
			/// <summary>
			/// Selects the last point in the group of points with the same X value.
			/// </summary>
			RightLimit
		}


		/// <summary>
		/// Occurs when the curve or one of its bound points changes.
		/// </summary>
		public event Action Changed;
		/// <summary>
		/// Raises the Changed event.
		/// </summary>
		protected void EmitChanged()
		{
			Changed?.Invoke();
		}


		TValue defaultValue = default;
		/// <summary>
		/// Gets the default value used when the curve has no available points or is outside the valid range.
		/// </summary>
		/// <returns>The curve's default value.</returns>
		public TValue GetDefaultValue()
		{
			return defaultValue;
		}
		/// <summary>
		/// Sets the curve's default value and raises the Changed event.
		/// </summary>
		/// <param name="value">The new default value.</param>
		public void SetDefaultValue(TValue value)
		{
			defaultValue = value;

			EmitChanged();
		}
		
		BiList<VXPoint> points = new();
		Dictionary<VXPoint,Action> pointBindInfos = new();

		/// <summary>
		/// Determines whether the specified point is bound to the current curve.
		/// </summary>
		/// <param name="point">The point to check.</param>
		/// <returns>true if the point is bound; otherwise, false.</returns>
		protected bool IsPointBound(VXPoint point)
		{
			return pointBindInfos.ContainsKey(point);
		}
		/// <summary>
		/// Binds the specified point to the current curve so that changes to the point automatically update the curve.
		/// </summary>
		/// <param name="point">The point to bind.</param>
		protected void BindPoint(VXPoint point)
		{
			var callAdapt = ()=>{
				AdaptPoint(point);
			};
			point.XChanged+=callAdapt;
			point.Changed+=EmitChanged;
			pointBindInfos.Add(point,callAdapt);
		}
		/// <summary>
		/// Removes the binding between the specified point and the current curve.
		/// </summary>
		/// <param name="point">The point to unbind.</param>
		protected void UnbindPoint(VXPoint point)
		{
			point.XChanged-=pointBindInfos[point];
			point.Changed-=EmitChanged;
			pointBindInfos.Remove(point);
		}

		/// <summary>
		/// Finds the index of the nearest point whose X value is less than or equal to the specified value in the X-sorted points, and indicates whether an exactly matching X value exists.
		/// </summary>
		/// <param name="x">The X value to search for.</param>
		/// <returns>A tuple containing the nearest point's index and whether an exact X match exists.</returns>
		public (int index,bool isAt) GetPointIndexAmongNearestEqualXPointsAtOrBefore(double x)
		{
			if(double.IsNaN(x)) return (-1,false);
			if(points.Count > 0)
			{
				if(x < points[0].GetX()) return (-1,false);
				if(x > points[points.Count - 1].GetX()) return (points.Count - 1,false);
			}

			int left = 0;
			int right = Count - 1;

			while(left <= right)
			{
				var mid = left + (right - left) / 2;
				var mpx = points[mid].GetX();
				if(x == mpx)
				{
					return (mid,true);
				}
				else if(x > mpx || double.IsNaN(mpx))
				{
					left = mid + 1;
				}
				else if(x < mpx)
				{
					right = mid - 1;
				}
				else
				{
					throw new Exception("Bad compare between " + x.ToString() + " and " + mpx.ToString() + ". This is a bug.");
				}
			}

			// x在right到left的范围内（此时right小于left）
			return (right,false);
		}

		/// <summary>
		/// Gets the start index of the contiguous group of points that share the same X value as the point at the specified index.
		/// </summary>
		/// <param name="index">The index of any point in the equal-X group.</param>
		/// <returns>The start index of the equal-X group.</returns>
		public int GetEqualXPointsBeginIndex(int index)
		{
			if(index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));

			var i = index;
			var pt = GetPointAt(index);
			while(i - 1 >= 0 && pt.GetX() == GetPointAt(i - 1).GetX())
			{
				i--;
			}
			return i;
		}
		/// <summary>
		/// Gets the end index of the contiguous group of points that share the same X value as the point at the specified index.
		/// </summary>
		/// <param name="index">The index of any point in the equal-X group.</param>
		/// <returns>The end index of the equal-X group.</returns>
		public int GetEqualXPointsEndIndex(int index)
		{
			if(index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));

			var i = index;
			var pt = GetPointAt(index);
			while(i + 1 < Count && pt.GetX() == GetPointAt(i + 1).GetX())
			{
				i++;
			}
			return i;
		}

		/// <summary>
		/// Gets the index of the point that owns the X value for the point at the specified index, according to the evaluation mode.
		/// </summary>
		/// <param name="index">The point index.</param>
		/// <param name="evaluationMode">The evaluation mode.</param>
		/// <returns>The index of the point that owns the X value, or -1 if none exists.</returns>
		public int GetPointIndexOwnsXOfPointAt(int index,EvaluationMode evaluationMode = EvaluationMode.Normal)
		{
			if(evaluationMode == EvaluationMode.LeftLimit)
			{
				return GetEqualXPointsBeginIndex(index) - 1;
			}
			else if(evaluationMode == EvaluationMode.RightLimit)
			{
				return GetEqualXPointsEndIndex(index);
			}

			// 使用最右侧的不具有yieldsX的点
			int ownerIndex = -1;
			var pt = GetPointAt(index);
			for(int i = index;i < Count && GetPointAt(i).GetX() == pt.GetX();i++)
			{
				if(!GetPointAt(i).GetYieldsX())
				{
					ownerIndex = i;
				}
			}
			if(ownerIndex >= 0) return ownerIndex;

			for(int i = index - 1;;i--)
			{
				if(i < 0 || !GetPointAt(i).GetYieldsX() || GetPointAt(i).GetX() != pt.GetX())
				{
					return i;
				}
			}
		}
		/// <summary>
		/// Gets the index of the point that owns the specified X value, according to the evaluation mode.
		/// </summary>
		/// <param name="x">The X value to query.</param>
		/// <param name="evaluationMode">The evaluation mode.</param>
		/// <returns>The index of the point that owns the X value, or -1 if none exists.</returns>
		public int GetPointIndexOwns(double x,EvaluationMode evaluationMode = EvaluationMode.Normal)
		{
			var ld = GetPointIndexAmongNearestEqualXPointsAtOrBefore(x);
			if(!ld.isAt) return ld.index;

			return GetPointIndexOwnsXOfPointAt(ld.index,evaluationMode);
		}

		/// <summary>
		/// Computes the insertion index for a new point with the specified X value and equal-X sort index.
		/// </summary>
		/// <param name="x">The X value of the new point.</param>
		/// <param name="equalXSortIndex">The equal-X sort index of the new point.</param>
		/// <returns>The index at which the new point should be inserted.</returns>
		protected int GetAdaptedIndex(double x,int equalXSortIndex)
		{
			var index = GetPointIndexAmongNearestEqualXPointsAtOrBefore(x).index + 1;

			while(true)
			{
				if(index - 1 >= 0 && x == GetPointAt(index - 1).GetX() && GetPointAt(index - 1).GetEqualXSortIndex() > equalXSortIndex)
				{
					index--;
				}
				else if(index < Count && x == GetPointAt(index).GetX() && GetPointAt(index).GetEqualXSortIndex() <= equalXSortIndex)
				{
					index++;
				}
				else
				{
					break;
				}
			}
			
			return index;
		}
		/// <summary>
		/// Repositions the specified point in the curve after its X value or equal-X sort index has changed.
		/// </summary>
		/// <param name="point">The point whose position may have changed.</param>
		protected void AdaptPoint(VXPoint point)
		{
			points.Remove(point);

			var index = GetAdaptedIndex(point.GetX(),point.GetEqualXSortIndex());
			points.Insert(index,point);
		}


		/// <summary>
		/// Evaluates the curve at the specified X value using the specified evaluation mode.
		/// </summary>
		/// <param name="x">The X coordinate at which to evaluate the curve.</param>
		/// <param name="evaluationMode">The evaluation mode.</param>
		/// <returns>The curve value at the specified X coordinate.</returns>
		public TValue GetValue(double x,EvaluationMode evaluationMode = EvaluationMode.Normal)
		{
			var index = GetPointIndexOwns(x,evaluationMode);

			if(index >= 0)
			{
				var thisPoint = GetPointAt(index);
				var nextPoint = (index < Count - 1) ? GetPointAt(index + 1) : null;

				return thisPoint.GetValue(x,nextPoint);
			}
			else if(Count > 0)
			{
				return GetPointAt(0).GetValueBeforeFirst(x);
			}

			return defaultValue;
		}
		/// <summary>
		/// Gets a meta curve that represents the evaluated segments of the current curve.
		/// </summary>
		/// <param name="virtualLastX">An optional virtual start X value.</param>
		/// <param name="virtualNextX">An optional virtual end X value.</param>
		/// <returns>A meta curve representing the current curve's evaluated segments.</returns>
		public VXCurve<TValue> GetMetaCurve(double? virtualLastX = null,double? virtualNextX = null) // 每个点提供[自身x，下一个点x)范围内的meta曲线，因此在交界处会存在x位置重复的点
		{
			if(Count > 0)
			{
				if(virtualLastX.HasValue) virtualLastX = Math.Min(virtualLastX.Value,GetPointAt(0).GetX());
				if(virtualNextX.HasValue) virtualNextX = Math.Max(virtualNextX.Value,GetPointAt(Count - 1).GetX());
			}

			static bool Validate(VXCurve<TValue> curve,double? expectedBegin,double? expectedEnd)
			{
				if(curve.Count < ((expectedBegin.HasValue ? 1 : 0) + (expectedEnd.HasValue ? 1 : 0)))
					return false;
				if(expectedBegin.HasValue && curve.GetPointAt(0).GetX() != expectedBegin.Value)
					return false;
				if(expectedEnd.HasValue && curve.GetPointAt(curve.Count - 1).GetX() != expectedEnd.Value)
					return false;
				return true;
			}

			VXCurve<TValue> mcurve = new(defaultValue);

			for(int i = 0;i < points.Count;i++)
			{
				var thisPoint = points[i];
				var nextPoint = (i < points.Count - 1) ? points[i + 1] : null;
				if(i == 0)
				{
					var temp = thisPoint.GetMetaCurveBeforeFirst(virtualLastX);
					if(!Validate(temp,virtualLastX,thisPoint.GetX()))
						throw new Exception("Bad meta curve.");
					mcurve.MergeCurve(temp);
				}
				{
					var temp = thisPoint.GetMetaCurve(nextPoint,virtualNextX);
					if(!Validate(temp,thisPoint.GetX(),nextPoint?.GetX() ?? virtualNextX))
						throw new Exception("Bad meta curve.");
					mcurve.MergeCurve(temp);
				}
			}

			return mcurve;
		}

		/// <summary>
		/// Gets the X value of the curve's first point, or 0 if the curve is empty.
		/// </summary>
		/// <returns>The X value of the first point, or 0 if the curve is empty.</returns>
		public double GetHead()
		{
			if(Count > 0)return GetPointAt(0).GetX();
			else return 0;
		}
		/// <summary>
		/// Gets the X value of the curve's last point, or 0 if the curve is empty.
		/// </summary>
		/// <returns>The X value of the last point, or 0 if the curve is empty.</returns>
		public double GetTail()
		{
			if(Count > 0)return GetPointAt(Count - 1).GetX();
			else return 0;
		}
		/// <summary>
		/// Gets the X span between the first and last points of the curve, or 0 if the curve is empty.
		/// </summary>
		/// <returns>The X span of the curve, or 0 if the curve is empty.</returns>
		public double GetLength()
		{
			if(Count > 0)return (double)(GetTail() - GetHead());
			else return 0;
		}

		/// <summary>
		/// Gets a copy of all points in their current order.
		/// </summary>
		/// <returns>A list containing all points in the curve.</returns>
		public List<VXPoint> GetPoints()
		{
			return new(points);
		}
		/// <summary>
		/// Gets the number of points in the curve.
		/// </summary>
		/// <value>The number of points currently stored in the curve.</value>
		public int Count => points.Count;
		/// <summary>
		/// Determines whether the curve contains the specified point.
		/// </summary>
		/// <param name="point">The point to check.</param>
		/// <returns>true if the curve contains the point; otherwise, false.</returns>
		public bool ContainsPoint(VXPoint point)
		{
			return point != null && points.Contains(point);
		}
		/// <summary>
		/// Adds a point to the curve and inserts it at the correct position based on its X value and equal-X sort index.
		/// </summary>
		/// <param name="point">The point to add.</param>
		/// <returns>The index of the newly inserted point.</returns>
		public int AddPoint(VXPoint point)
		{
			ArgumentNullException.ThrowIfNull(point);
			if(ContainsPoint(point)) throw new ArgumentException("Specified point is already in this curve.");
			BindPoint(point);
			var index = GetAdaptedIndex(point.GetX(),point.GetEqualXSortIndex());

			points.Insert(index,point);

			EmitChanged();
			return index;
		}
		/// <summary>
		/// Removes the specified point from the curve.
		/// </summary>
		/// <param name="point">The point to remove.</param>
		public void RemovePoint(VXPoint point)
		{
			ArgumentNullException.ThrowIfNull(point);
			if(!ContainsPoint(point)) throw new ArgumentException("This curve does not contain specified point.");
			UnbindPoint(point);

			points.Remove(point);

			EmitChanged();
		}
		/// <summary>
		/// Removes all points from the curve and unbinds them.
		/// </summary>
		public void ClearPoints()
		{
			foreach(var e in points)
			{
				UnbindPoint(e);
			}
			points.Clear();

			EmitChanged();
		}

		/// <summary>
		/// Gets the point at the specified index.
		/// </summary>
		/// <param name="index">The index of the point to get.</param>
		/// <returns>The point at the specified index.</returns>
		public VXPoint GetPointAt(int index)
		{
			if(index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
			return points[index];
		}
		/// <summary>
		/// Gets the index of the specified point in the curve.
		/// </summary>
		/// <param name="point">The point to find.</param>
		/// <returns>The index of the point, or -1 if it does not exist.</returns>
		public int IndexOf(VXPoint point)
		{
			return points.IndexOf(point);
		}
		/// <summary>
		/// Removes the point at the specified index.
		/// </summary>
		/// <param name="index">The index of the point to remove.</param>
		public void RemovePointAt(int index)
		{
			if(index < 0 || index >= points.Count) throw new ArgumentOutOfRangeException(nameof(index));
			RemovePoint(GetPointAt(index));
		}


		/// <summary>
		/// Merges the points from another curve into the current curve.
		/// </summary>
		/// <param name="curve">The source curve to merge.</param>
		/// <param name="clonePoint">true to clone the points from the source curve; false to reuse the point instances directly.</param>
		public void MergeCurve(VXCurve<TValue> curve,bool clonePoint = true)
		{
			ArgumentNullException.ThrowIfNull(curve);

			if(curve == this)
			{
				if(!clonePoint) return;

				var pts = curve.GetPoints();
				foreach(var e in pts)
				{
					AddPoint(e.Clone());
				}

				return;
			}

			for(int i = 0;i < curve.Count;i++)
			{
				var pt = clonePoint ? curve[i].Clone() : curve[i];
				if(!ContainsPoint(pt))
				{
					AddPoint(pt);
				}
			}
		}


		/// <summary>
		/// Represents a point in a curve and defines how values are evaluated around it.
		/// </summary>
		public abstract class VXPoint : ICloneable<VXPoint>
		{
			/// <summary>
			/// Initializes a new point with an X coordinate of 0.
			/// </summary>
			public VXPoint(){}
			/// <summary>
			/// Initializes a new point at the specified X coordinate.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			public VXPoint(double x)
			{
				SetX(x);
			}

			/// <summary>
			/// Clones the current point, creating a new instance with no event subscriptions.
			/// </summary>
			/// <returns>A copy of the current point.</returns>
			public virtual VXPoint Clone()
			{
				var clone = (VXPoint)MemberwiseClone();
				clone.XChanged = null;
				clone.Changed = null;
				return clone;
			}


			double x = 0;
			/// <summary>
			/// Gets the point's X coordinate.
			/// </summary>
			/// <returns>The point's X coordinate.</returns>
			public double GetX()
			{
				return x;
			}
			/// <summary>
			/// Sets the point's X coordinate and raises the XChanged and Changed events when the value changes.
			/// </summary>
			/// <param name="value">The new X coordinate.</param>
			public void SetX(double value)
			{
				if(x == value)return;
				x = value;

				XChanged?.Invoke();
				EmitChanged();
			}
			int equalXSortIndex = 0;
			/// <summary>
			/// Gets the sort index of the point among points with the same X value.
			/// </summary>
			/// <returns>The equal-X sort index.</returns>
			public int GetEqualXSortIndex()
			{
				return equalXSortIndex;
			}
			/// <summary>
			/// Sets the sort index of the point among points with the same X value and raises the XChanged and Changed events when the value changes.
			/// </summary>
			/// <param name="value">The new equal-X sort index.</param>
			public void SetEqualXSortIndex(int value)
			{
				if(equalXSortIndex == value)return;
				equalXSortIndex = value;

				XChanged?.Invoke();
				EmitChanged();
			}
			/// <summary>
			/// Occurs when the point's X coordinate or equal-X sort index changes.
			/// </summary>
			public event Action XChanged;

			bool yieldsX = false;
			/// <summary>
			/// Gets whether this point yields ownership of its own X coordinate; in Normal mode, a preceding point that does not yield takes ownership of that X value.
			/// </summary>
			/// <returns>true if this point yields ownership of its own X coordinate; otherwise, false.</returns>
			public bool GetYieldsX()
			{
				return yieldsX;
			}
			/// <summary>
			/// Sets whether this point yields ownership of its own X coordinate.
			/// </summary>
			/// <param name="value">true to yield ownership of its own X coordinate.</param>
			public void SetYieldsX(bool value)
			{
				yieldsX = value;

				EmitChanged();
			}

			/// <summary>
			/// Occurs when the point changes.
			/// </summary>
			public event Action Changed;
			/// <summary>
			/// Raises the Changed event.
			/// </summary>
			protected void EmitChanged()
			{
				Changed?.Invoke();
			}


			// 当这个点是第一个点时处理其左侧
			/// <summary>
			/// Evaluates the curve before the first point at the specified X value.
			/// </summary>
			/// <param name="x">The X coordinate at which to evaluate.</param>
			/// <returns>The curve value before the first point.</returns>
			public abstract TValue GetValueBeforeFirst(double x);
			/// <summary>
			/// Gets a meta curve representing the region before the first point.
			/// </summary>
			/// <param name="virtualLastX">An optional virtual start X value.</param>
			/// <returns>A meta curve representing the region before the first point.</returns>
			public abstract VXCurve<TValue> GetMetaCurveBeforeFirst(double? virtualLastX = null);
			// 参考元数据曲线
			// 如果virtualLastX不为null，应有与其x位置相同的首点；无论如何应有与当前点x位置相同的末点。同时需要首点与末点时至少应有两个点，即使它们可能x位置相同

			// 处理从这个点到下一个点之间
			/// <summary>
			/// Evaluates the segment between the current point and the next point at the specified X value.
			/// </summary>
			/// <param name="x">The X coordinate at which to evaluate.</param>
			/// <param name="nextPoint">The next point, or null if there is none.</param>
			/// <returns>The value of the segment at the specified X coordinate.</returns>
			public abstract TValue GetValue(double x,VXPoint nextPoint);
			/// <summary>
			/// Performs a fast evaluation at the current point's own X coordinate.
			/// </summary>
			/// <returns>The value at the current point.</returns>
			public abstract TValue GetValue(); // 处于当前x时进行快速求值
			/// <summary>
			/// Gets a meta curve representing the segment between the current point and the next point.
			/// </summary>
			/// <param name="nextPoint">The next point, or null if there is none.</param>
			/// <param name="virtualNextX">An optional virtual end X value.</param>
			/// <returns>A meta curve representing the current segment.</returns>
			public abstract VXCurve<TValue> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null);
			// 参考元数据曲线
			// 无论如何应有与当前点x位置相同的首点；如果nextPoint/virtualNextX不为null，应有与其（优先级按顺序）x位置相同的末点。同时需要首点与末点时至少应有两个点，即使它们可能x位置相同
			
		
		
			/// <summary>
			/// Gets or sets the point's X coordinate.
			/// </summary>
			/// <value>The point's X coordinate.</value>
			public double X {get => GetX(); set => SetX(value);}
			/// <summary>
			/// Gets or sets the sort index used to order points that share the same X value.
			/// </summary>
			/// <value>The equal-X sort index.</value>
			public int EqualXSortIndex {get => GetEqualXSortIndex(); set => SetEqualXSortIndex(value);}
			/// <summary>
			/// Gets or sets a value indicating whether this point yields ownership of its own X coordinate.
			/// </summary>
			/// <value>true if this point yields ownership of its own X coordinate; otherwise, false.</value>
			public bool YieldsX { get => GetYieldsX(); set => SetYieldsX(value); }
		}

		/// <summary>
		/// Represents a curve point that returns a constant value for its segment.
		/// </summary>
		public class ValuedPoint : VXPoint
		{
			/// <summary>
			/// Initializes a new valued point with the default value.
			/// </summary>
			public ValuedPoint(){}
			/// <summary>
			/// Initializes a new valued point at the specified X coordinate with the specified value.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The constant value returned by the point.</param>
			public ValuedPoint(double x,TValue value) : base(x)
			{
				SetValue(value);
			}


			TValue value = default;
			/// <summary>
			/// Sets the point's value and raises the Changed event.
			/// </summary>
			/// <param name="value">The new value.</param>
			public void SetValue(TValue value)
			{
				this.value = value;
				EmitChanged();
			}

			/// <inheritdoc/>
			public override TValue GetValueBeforeFirst(double x)
			{
				return value;
			}
			/// <inheritdoc/>
			public override TValue GetValue(double x,VXPoint nextPoint)
			{
				return value;
			}
			/// <inheritdoc/>
			public override TValue GetValue()
			{
				return value;
			}

			/// <inheritdoc/>
			public override VXCurve<TValue> GetMetaCurveBeforeFirst(double? virtualLastX = null)
			{
				var temp = new VXCurve<TValue>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				if(virtualLastX.HasValue) temp.AddPoint(new ValuedPoint(virtualLastX.Value,GetValue()));

				return temp;
			}

			/// <inheritdoc/>
			public override VXCurve<TValue> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null)
			{
				var temp = new VXCurve<TValue>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				var nx = nextPoint?.GetX() ?? virtualNextX;
				if(nx.HasValue) temp.AddPoint(new ValuedPoint(nx.Value,GetValue()));

				return temp;
			}


			/// <summary>
			/// Gets or sets the constant value returned by this point.
			/// </summary>
			/// <value>The value returned by the point.</value>
			public TValue Value {get => GetValue(); set => SetValue(value);}
		}

		
		/// <summary>
		/// Represents a curve point that evaluates its segment using user-supplied delegates.
		/// </summary>
		public class FunctionPoint : VXPoint
		{
			/// <summary>
			/// Initializes a new function point with default evaluators that return the default value.
			/// </summary>
			public FunctionPoint()
			{
				SetEvaluateFunction((double x,VXPoint nextPoint) => default(TValue));
				SetEvaluateFunctionBeforeFirst((double x) => default(TValue));
			}
			/// <summary>
			/// Initializes a new function point at the specified X coordinate with the specified evaluators.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="evaluateFunction">The delegate used to evaluate the segment between this point and the next point.</param>
			/// <param name="evaluateFunctionBeforeFirst">The delegate used to evaluate the region before the first point.</param>
			public FunctionPoint(double x,EvaluateFunction evaluateFunction,EvaluateFunctionBeforeFirst evaluateFunctionBeforeFirst) : base(x)
			{
				SetEvaluateFunction(evaluateFunction);
				SetEvaluateFunctionBeforeFirst(evaluateFunctionBeforeFirst);
			}

			/// <summary>
			/// Evaluates the segment between the current point and the next point at the specified X coordinate.
			/// </summary>
			/// <param name="x">The X coordinate at which to evaluate.</param>
			/// <param name="nextPoint">The next point, or null if there is none.</param>
			/// <returns>The evaluated value.</returns>
			public delegate TValue EvaluateFunction(double x,VXPoint nextPoint);
			EvaluateFunction evaluateFunction = null;
			/// <summary>
			/// Gets the delegate used to evaluate the segment between the current point and the next point.
			/// </summary>
			/// <returns>The delegate that evaluates the segment value.</returns>
			public EvaluateFunction GetEvaluateFunction()
			{
				return evaluateFunction;
			}
			/// <summary>
			/// Sets the delegate used to evaluate the segment between the current point and the next point.
			/// </summary>
			/// <param name="value">The delegate that evaluates the segment value.</param>
			public void SetEvaluateFunction(EvaluateFunction value)
			{
				ArgumentNullException.ThrowIfNull(value);
				evaluateFunction = value;
				EmitChanged();
			}

			/// <summary>
			/// Evaluates the curve before the first point at the specified X coordinate.
			/// </summary>
			/// <param name="x">The X coordinate at which to evaluate.</param>
			/// <returns>The evaluated value.</returns>
			public delegate TValue EvaluateFunctionBeforeFirst(double x);
			EvaluateFunctionBeforeFirst evaluateFunctionBeforeFirst = null;
			/// <summary>
			/// Gets the delegate used to evaluate the region before the first point.
			/// </summary>
			/// <returns>The delegate that evaluates values before the first point.</returns>
			public EvaluateFunctionBeforeFirst GetEvaluateFunctionBeforeFirst()
			{
				return evaluateFunctionBeforeFirst;
			}
			/// <summary>
			/// Sets the delegate used to evaluate the region before the first point.
			/// </summary>
			/// <param name="value">The delegate that evaluates values before the first point.</param>
			public void SetEvaluateFunctionBeforeFirst(EvaluateFunctionBeforeFirst value)
			{
				ArgumentNullException.ThrowIfNull(value);
				evaluateFunctionBeforeFirst = value;
				EmitChanged();
			}

			int metaSamplingCount = 16;
			/// <summary>
			/// Gets the number of samples used when generating a meta curve.
			/// </summary>
			/// <returns>The number of meta curve samples.</returns>
			public int GetMetaSamplingCount()
			{
				return metaSamplingCount;
			}
			/// <summary>
			/// Sets the number of samples used when generating a meta curve. The minimum value is 2.
			/// </summary>
			/// <param name="value">The new sample count.</param>
			public void SetMetaSamplingCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,2);

				if(metaSamplingCount == value)return;

				metaSamplingCount = value;

				EmitChanged();
			}


			/// <inheritdoc/>
			public override TValue GetValueBeforeFirst(double x)
			{
				return evaluateFunctionBeforeFirst(x);
			}
			/// <inheritdoc/>
			public override TValue GetValue(double x,VXPoint nextPoint)
			{
				return evaluateFunction(x,nextPoint);
			}
			/// <inheritdoc/>
			public override TValue GetValue()
			{
				return evaluateFunction(GetX(),null);
			}

			/// <inheritdoc/>
			public override VXCurve<TValue> GetMetaCurveBeforeFirst(double? virtualLastX = null)
			{
				var temp = new VXCurve<TValue>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				if(!virtualLastX.HasValue) return temp;

				for(int i = 1;i < GetMetaSamplingCount();i++)
				{
					var x = (double)i / (double)(GetMetaSamplingCount() - 1) * (virtualLastX.Value - GetX()) + GetX();
					temp.AddPoint(new ValuedPoint(x,GetValueBeforeFirst(x)));
				}

				return temp;
			}

			/// <inheritdoc/>
			public override VXCurve<TValue> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null)
			{
				var temp = new VXCurve<TValue>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				var nx = nextPoint?.GetX() ?? virtualNextX;
				if(!nx.HasValue) return temp;

				for(int i = 1;i < GetMetaSamplingCount();i++)
				{
					var x = (double)i / (double)(GetMetaSamplingCount() - 1) * (nx.Value - GetX()) + GetX();
					temp.AddPoint(new ValuedPoint(x,GetValue(x,nextPoint)));
				}

				return temp;
			}
		}


		/// <summary>
		/// Gets or sets the default value returned when the curve cannot be evaluated.
		/// </summary>
		/// <value>The default value of the curve.</value>
		public TValue DefaultValue{
			get => GetDefaultValue();
			set => SetDefaultValue(value);
		}
		/// <summary>
		/// Gets or sets all points in the curve.
		/// </summary>
		/// <value>A list containing the points in the curve. Assigning a list updates the curve to contain exactly those points.</value>
		public List<VXPoint> Points{
			get => GetPoints();
			set
			{
				ArgumentNullException.ThrowIfNull(value);
				foreach(var e in value)
				{
					ArgumentNullException.ThrowIfNull(e);
				}

				foreach(var e in value)
				{
					if(!ContainsPoint(e))
					{
						AddPoint(e);
					}
				}
				var newPointsHashSet = value.ToHashSet();
				for(int i = 0;i < Count;i++)
				{
					var pt = GetPointAt(i);
					if(!newPointsHashSet.Contains(pt))
					{
						RemovePoint(pt);
						i--;
					}
				}
			}
		}
	}

	namespace NXCurvePoints
	{
		/// <summary>
		/// Represents a curve point that performs linear interpolation to the next point.
		/// </summary>
		public class LinearPoint : NXCurve.ValuedPoint
		{
			/// <summary>
			/// Initializes a new linear point with an X coordinate and value of 0.
			/// </summary>
			public LinearPoint(){}
			/// <summary>
			/// Initializes a new linear point at the specified X coordinate with the specified value.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The value of the point.</param>
			public LinearPoint(double x,double value) : base(x,value){}

			
			/// <inheritdoc/>
			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null || this.GetX() == nextPoint.GetX())return GetValue();

				return GetValue() + (x - this.GetX()) * ((nextPoint.GetValue() - GetValue()) / (nextPoint.GetX() - this.GetX()));
			}

			/// <inheritdoc/>
			public override VXCurve<double> GetMetaCurve(NXCurve.VXPoint nextPoint,double? virtualNextX = null)
			{
				if(nextPoint == null) return base.GetMetaCurve(nextPoint,virtualNextX);

				var temp = new NXCurve();

				temp.AddPoint(new LinearPoint(GetX(),GetValue()));
				temp.AddPoint(new LinearPoint(nextPoint.GetX(),nextPoint.GetValue()));
	
				return temp;
			}
		}

		/// <summary>
		/// Represents a curve point that performs cubic Bezier interpolation to the next point.
		/// </summary>
		public class BezierPoint : NXCurve.ValuedPoint
		{
			/// <summary>
			/// Initializes a new Bezier point with an X coordinate and value of 0 and default handle offsets and interpolation count.
			/// </summary>
			public BezierPoint(){}
			/// <summary>
			/// Initializes a new Bezier point at the specified X coordinate with the specified value.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The value of the point.</param>
			public BezierPoint(double x,double value) : base(x,value){}
			/// <summary>
			/// Initializes a new Bezier point with the specified coordinates, handle offsets, and interpolation count.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The value of the point.</param>
			/// <param name="inHandleX">The X offset of the in handle.</param>
			/// <param name="inHandleY">The Y offset of the in handle.</param>
			/// <param name="outHandleX">The X offset of the out handle.</param>
			/// <param name="outHandleY">The Y offset of the out handle.</param>
			/// <param name="interpolationCount">The number of interpolated points used when generating the Bezier curve.</param>
			public BezierPoint(double x,double value,double inHandleX,double inHandleY,double outHandleX,double outHandleY,int interpolationCount = 16) : this(x,value)
			{
				SetInHandleX(inHandleX);
				SetInHandleY(inHandleY);
				SetOutHandleX(outHandleX);
				SetOutHandleY(outHandleY);
				SetInterpolationCount(interpolationCount);
			}


			double inHandleX = 0;
			double inHandleY = 0;

			double outHandleX = 0;
			double outHandleY = 0;

			int interpolationCount = 16;

			/// <summary>
			/// Gets the X offset of the in handle.
			/// </summary>
			/// <returns>The X offset of the in handle.</returns>
			public double GetInHandleX()
			{
				return inHandleX;
			}
			/// <summary>
			/// Sets the X offset of the in handle and raises the Changed event.
			/// </summary>
			/// <param name="value">The new X offset of the in handle.</param>
			public void SetInHandleX(double value)
			{
				if(inHandleX == value)return;
				inHandleX = value;
				EmitChanged();
			}

			/// <summary>
			/// Gets the Y offset of the in handle.
			/// </summary>
			/// <returns>The Y offset of the in handle.</returns>
			public double GetInHandleY()
			{
				return inHandleY;
			}
			/// <summary>
			/// Sets the Y offset of the in handle and raises the Changed event.
			/// </summary>
			/// <param name="value">The new Y offset of the in handle.</param>
			public void SetInHandleY(double value)
			{
				if(inHandleY == value)return;
				inHandleY = value;
				EmitChanged();
			}

			/// <summary>
			/// Gets the X offset of the out handle.
			/// </summary>
			/// <returns>The X offset of the out handle.</returns>
			public double GetOutHandleX()
			{
				return outHandleX;
			}
			/// <summary>
			/// Sets the X offset of the out handle and raises the Changed event.
			/// </summary>
			/// <param name="value">The new X offset of the out handle.</param>
			public void SetOutHandleX(double value)
			{
				if(outHandleX == value)return;
				outHandleX = value;
				EmitChanged();
			}

			/// <summary>
			/// Gets the Y offset of the out handle.
			/// </summary>
			/// <returns>The Y offset of the out handle.</returns>
			public double GetOutHandleY()
			{
				return outHandleY;
			}
			/// <summary>
			/// Sets the Y offset of the out handle and raises the Changed event.
			/// </summary>
			/// <param name="value">The new Y offset of the out handle.</param>
			public void SetOutHandleY(double value)
			{
				if(outHandleY == value)return;
				outHandleY = value;
				EmitChanged();
			}

			/// <summary>
			/// Gets the number of interpolated points used when generating the Bezier curve.
			/// </summary>
			/// <returns>The number of interpolation points.</returns>
			public int GetInterpolationCount()
			{
				return interpolationCount;
			}
			/// <summary>
			/// Sets the number of interpolated points used when generating the Bezier curve. The minimum value is 1.
			/// </summary>
			/// <param name="value">The new number of interpolation points.</param>
			public void SetInterpolationCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,1);

				if(interpolationCount == value)return;
				interpolationCount = value;
				EmitChanged();
			}


			/// <inheritdoc/>
			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null)return GetValue();

				return GetMetaCurve(nextPoint).GetValue(x);
			}
		
			/// <inheritdoc/>
			public override VXCurve<double> GetMetaCurve(NXCurve.VXPoint nextPoint,double? virtualNextX = null)
			{
				if(nextPoint == null)return base.GetMetaCurve(nextPoint,virtualNextX);

				var nextBezier = nextPoint as BezierPoint;
				double thisOutX = outHandleX;
				double thisOutY = outHandleY;
				double nextInX = nextBezier?.inHandleX ?? 0;
				double nextInY = nextBezier?.inHandleY ?? 0;
				
				List<Vector2Double> bezierControlPoints = new();
				bezierControlPoints.Add(new(GetX(),GetValue()));
				bezierControlPoints.Add(new(GetX() + thisOutX,GetValue() + thisOutY));
				bezierControlPoints.Add(new(nextPoint.GetX() + nextInX,nextPoint.GetValue() + nextInY));
				bezierControlPoints.Add(new(nextPoint.GetX(),nextPoint.GetValue()));
				var result = Bezier.GetPoints(bezierControlPoints,interpolationCount);


				VXCurve<double> metaCurve = new();
				for(int i = 0;i < result.Count;i++)
				{
					metaCurve.AddPoint(new LinearPoint(Math.Clamp(result[i].X,GetX(),Math.Max(nextPoint.GetX(),GetX())),result[i].Y));
				}
				return metaCurve;
			}
		
		
			/// <summary>
			/// Gets or sets the X offset of the in handle.
			/// </summary>
			/// <value>The X offset of the in handle.</value>
			public double InHandleX {get => GetInHandleX(); set => SetInHandleX(value);}
			/// <summary>
			/// Gets or sets the Y offset of the in handle.
			/// </summary>
			/// <value>The Y offset of the in handle.</value>
			public double InHandleY {get => GetInHandleY(); set => SetInHandleY(value);}
			/// <summary>
			/// Gets or sets the X offset of the out handle.
			/// </summary>
			/// <value>The X offset of the out handle.</value>
			public double OutHandleX {get => GetOutHandleX(); set => SetOutHandleX(value);}
			/// <summary>
			/// Gets or sets the Y offset of the out handle.
			/// </summary>
			/// <value>The Y offset of the out handle.</value>
			public double OutHandleY {get => GetOutHandleY(); set => SetOutHandleY(value);}
			/// <summary>
			/// Gets or sets the number of interpolated points used when generating the Bezier curve.
			/// </summary>
			/// <value>The number of interpolation points.</value>
			public int InterpolationCount {get => GetInterpolationCount(); set => SetInterpolationCount(value);}
		}

		/// <summary>
		/// Specifies the easing function used for interpolation.
		/// </summary>
		public enum EasingType
		{
			/// <summary>
			/// Uses the sine easing function.
			/// </summary>
			Sine,
			/// <summary>
			/// Uses the quadratic easing function.
			/// </summary>
			Quad,
			/// <summary>
			/// Uses the cubic easing function.
			/// </summary>
			Cubic,
			/// <summary>
			/// Uses the quartic easing function.
			/// </summary>
			Quart,
			/// <summary>
			/// Uses the quintic easing function.
			/// </summary>
			Quint,
			/// <summary>
			/// Uses the exponential easing function.
			/// </summary>
			Expo,
			/// <summary>
			/// Uses the circular easing function.
			/// </summary>
			Circ,
			/// <summary>
			/// Uses the back easing function.
			/// </summary>
			Back,
			/// <summary>
			/// Uses the elastic easing function.
			/// </summary>
			Elastic,
			/// <summary>
			/// Uses the bounce easing function.
			/// </summary>
			Bounce
		}
		/// <summary>
		/// Specifies the direction of the easing function.
		/// </summary>
		public enum EasingDirection
		{
			/// <summary>
			/// Eases in from the start value.
			/// </summary>
			In,
			/// <summary>
			/// Eases out toward the end value.
			/// </summary>
			Out,
			/// <summary>
			/// Eases in and out within the same segment.
			/// </summary>
			InOut
		}

		/// <summary>
		/// Represents a curve point that performs easing interpolation to the next point.
		/// </summary>
		public class EasingPoint : NXCurve.ValuedPoint
		{
			/// <summary>
			/// Initializes a new easing point with an X coordinate and value of 0 and the default easing type and direction.
			/// </summary>
			public EasingPoint()
			{
				Init();
			}
			/// <summary>
			/// Initializes a new easing point at the specified X coordinate with the specified value.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The value of the point.</param>
			public EasingPoint(double x,double value) : base(x,value)
			{
				Init();
			}
			/// <summary>
			/// Initializes a new easing point at the specified X coordinate with the specified value, easing type, and easing direction.
			/// </summary>
			/// <param name="x">The X coordinate of the point.</param>
			/// <param name="value">The value of the point.</param>
			/// <param name="type">The easing type used for interpolation.</param>
			/// <param name="direction">The easing direction used for interpolation.</param>
			public EasingPoint(double x,double value,EasingType type,EasingDirection direction) : this(x,value)
			{
				Init();
				SetEasingType(type);
				SetEasingDirection(direction);
			}

			void Init()
			{
				easingHandler = GetEasingHandler(easingType);
				easingFunc = GetEasingFunc(easingHandler,GetEasingDirection());
			}


			EasingType easingType = EasingType.Sine;
			/// <summary>
			/// Gets the easing type.
			/// </summary>
			/// <returns>The current easing type.</returns>
			public EasingType GetEasingType()
			{
				return easingType;
			}
			/// <summary>
			/// Sets the easing type and raises the Changed event.
			/// </summary>
			/// <param name="value">The new easing type.</param>
			public void SetEasingType(EasingType value)
			{
				if(easingType == value)return;

				var handler = GetEasingHandler(value);
				var func = GetEasingFunc(handler,GetEasingDirection());

				if(handler == null || func == null) throw new ArgumentException("Unknown easing type " + value.ToString() + ".",nameof(value));

				easingHandler = handler;
				easingFunc = func;

				easingType = value;

				EmitChanged();
			}

			EasingDirection easingDirection = EasingDirection.In;
			/// <summary>
			/// Gets the easing direction.
			/// </summary>
			/// <returns>The current easing direction.</returns>
			public EasingDirection GetEasingDirection()
			{
				return easingDirection;
			}
			/// <summary>
			/// Sets the easing direction and raises the Changed event.
			/// </summary>
			/// <param name="value">The new easing direction.</param>
			public void SetEasingDirection(EasingDirection value)
			{
				if(easingDirection == value)return;

				var func = GetEasingFunc(easingHandler,value);

				if(func == null) throw new ArgumentException("Unknown easing direction " + value.ToString() + ".",nameof(value));

				easingFunc = func;

				easingDirection = value;

				EmitChanged();
			}

			int metaSamplingCount = 16;
			/// <summary>
			/// Gets the number of samples used when generating a meta curve.
			/// </summary>
			/// <returns>The number of meta curve samples.</returns>
			public int GetMetaSamplingCount()
			{
				return metaSamplingCount;
			}
			/// <summary>
			/// Sets the number of samples used when generating a meta curve. The minimum value is 2.
			/// </summary>
			/// <param name="value">The new sample count.</param>
			public void SetMetaSamplingCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,2);

				if(metaSamplingCount == value)return;

				metaSamplingCount = value;

				EmitChanged();
			}


			static EasingHandler GetEasingHandler(EasingType type)
			{
				switch(type)
				{
					case EasingType.Sine : return new SineEasingHandler();
					case EasingType.Quad : return new QuadEasingHandler();
					case EasingType.Cubic : return new CubicEasingHandler();
					case EasingType.Quart : return new QuartEasingHandler();
					case EasingType.Quint : return new QuintEasingHandler();
					case EasingType.Expo : return new ExpoEasingHandler();
					case EasingType.Circ : return new CircEasingHandler();
					case EasingType.Back : return new BackEasingHandler();
					case EasingType.Elastic : return new ElasticEasingHandler();
					case EasingType.Bounce : return new BounceEasingHandler();
				}
				return null;
			}
			static Func<double,double> GetEasingFunc(EasingHandler easingHandler,EasingDirection direction)
			{
				if(easingHandler == null) return null;

				switch(direction)
				{
					case EasingDirection.In : return easingHandler.GetValueIn;
					case EasingDirection.Out : return easingHandler.GetValueOut;
					case EasingDirection.InOut : return easingHandler.GetValueInOut;
				}
				return null;
			}


			EasingHandler easingHandler = null;
			Func<double,double> easingFunc = null;

			/// <inheritdoc/>
			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null || this.GetX() == nextPoint.GetX())return GetValue();

				return GetValue() + easingFunc((x - GetX()) / (nextPoint.GetX() - GetX())) * (nextPoint.GetValue() - GetValue());
			}

			/// <inheritdoc/>
			public override VXCurve<double> GetMetaCurve(NXCurve.VXPoint nextPoint,double? virtualNextX = null)
			{
				if(nextPoint == null) return base.GetMetaCurve(nextPoint,virtualNextX);

				var temp = new NXCurve();
				temp.AddPoint(new LinearPoint(GetX(),GetValue()));
				for(int i = 1;i < GetMetaSamplingCount() - 1;i++)
				{
					var x = (double)i / (double)(GetMetaSamplingCount() - 1) * (nextPoint.GetX() - GetX()) + GetX();
					temp.AddPoint(new LinearPoint(x,GetValue(x,nextPoint)));
				}
				temp.AddPoint(new LinearPoint(nextPoint.GetX(),nextPoint.GetValue()));
				return temp;
			}


			/// <summary>
			/// Gets or sets the easing type used by this point.
			/// </summary>
			/// <value>The easing type used by this point.</value>
			public EasingType EasingType {get => GetEasingType(); set => SetEasingType(value);}
			/// <summary>
			/// Gets or sets the easing direction used by this point.
			/// </summary>
			/// <value>The easing direction used by this point.</value>
			public EasingDirection EasingDirection {get => GetEasingDirection(); set => SetEasingDirection(value);}
			/// <summary>
			/// Gets or sets the number of samples used when generating a meta curve.
			/// </summary>
			/// <value>The number of meta curve samples.</value>
			public int MetaSamplingCount {get => GetMetaSamplingCount(); set => SetMetaSamplingCount(value);}
		}
	}
}
