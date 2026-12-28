global using NXCurve = L2750.VXCurve.VXCurve<double>;

using System;
using System.Collections.Generic;
using System.Linq;
using L2750.General;

/*
	Todo:
		EvaluationMode是否应该传给VXPoint
*/


namespace L2750.VXCurve
{
	public class VXCurve<VType> : Cloneable<VXCurve<VType>>
	{
		public VXCurve(){}
		public VXCurve(VType defaultValue)
		{
			SetDefaultValue(defaultValue);
		}

		public virtual VXCurve<VType> Clone()
		{
			return Clone(true);
		}
		public VXCurve<VType> Clone(bool clonePoint)
		{
			var clone = new VXCurve<VType>();
			clone.SetDefaultValue(GetDefaultValue());
			clone.MergeCurve(this,clonePoint);
			return clone;
		}

		public VXPoint this[int index]
		{
			get
			{
				return GetPointAt(index);
			}
		}

		public static implicit operator VXCurve<VType>(VType obj)
		{
			return new(obj);
		}


		public enum EvaluationMode
		{
			normal,
			leftLimit,
			rightLimit
		}


		public event Action Changed;
		protected void EmitChanged()
		{
			Changed?.Invoke();
		}


		VType defaultValue = default;
		public VType GetDefaultValue()
		{
			return defaultValue;
		}
		public void SetDefaultValue(VType value)
		{
			defaultValue = value;

			EmitChanged();
		}
		
		BiList<VXPoint> points = new();
		Dictionary<VXPoint,Action> pointBindInfos = new();

		protected bool IsPointBinded(VXPoint point)
		{
			return pointBindInfos.ContainsKey(point);
		}
		protected void BindPoint(VXPoint point)
		{
			var callAdapt = ()=>{
				AdaptPoint(point);
			};
			point.XChanged+=callAdapt;
			point.Changed+=EmitChanged;
			pointBindInfos.Add(point,callAdapt);
		}
		protected void UnbindPoint(VXPoint point)
		{
			point.XChanged-=pointBindInfos[point];
			point.Changed-=EmitChanged;
			pointBindInfos.Remove(point);
		}

		public (int index,bool isAt) GetPointIndexAmongNearestEqualXPointsAtOrBefore(double x)
		{
			if(double.IsNaN(x)) return (-1,false);
			if(points.Count > 0)
			{
				if(x < points[0].GetX()) return (-1,false);
				if(x > points[points.Count - 1].GetX()) return (points.Count - 1,false);
			}

			int left = 0;
			int right = GetPointCount() - 1;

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

		public int GetEqualXPointsBeginIndex(int index)
		{
			if(index < 0 || index >= GetPointCount()) throw new ArgumentOutOfRangeException(nameof(index));

			var i = index;
			var pt = GetPointAt(index);
			while(i - 1 >= 0 && pt.GetX() == GetPointAt(i - 1).GetX())
			{
				i--;
			}
			return i;
		}
		public int GetEqualXPointsEndIndex(int index)
		{
			if(index < 0 || index >= GetPointCount()) throw new ArgumentOutOfRangeException(nameof(index));

			var i = index;
			var pt = GetPointAt(index);
			while(i + 1 < GetPointCount() && pt.GetX() == GetPointAt(i + 1).GetX())
			{
				i++;
			}
			return i;
		}

		public int GetPointIndexOwnsXOfPointAt(int index,EvaluationMode evaluationMode = EvaluationMode.normal)
		{
			if(evaluationMode == EvaluationMode.leftLimit)
			{
				return GetEqualXPointsBeginIndex(index) - 1;
			}
			else if(evaluationMode == EvaluationMode.rightLimit)
			{
				return GetEqualXPointsEndIndex(index);
			}

			// 使用最右侧的不具有yieldSelfX的点
			int ownerIndex = -1;
			var pt = GetPointAt(index);
			for(int i = index;i < GetPointCount() && GetPointAt(i).GetX() == pt.GetX();i++)
			{
				if(!GetPointAt(i).GetYieldsSelfX())
				{
					ownerIndex = i;
				}
			}
			if(ownerIndex >= 0) return ownerIndex;

			for(int i = index - 1;;i--)
			{
				if(i < 0 || !GetPointAt(i).GetYieldsSelfX() || GetPointAt(i).GetX() != pt.GetX())
				{
					return i;
				}
			}
		}
		public int GetPointIndexOwns(double x,EvaluationMode evaluationMode = EvaluationMode.normal)
		{
			var ld = GetPointIndexAmongNearestEqualXPointsAtOrBefore(x);
			if(!ld.isAt) return ld.index;

			return GetPointIndexOwnsXOfPointAt(ld.index,evaluationMode);
		}

		protected int GetAdaptedIndex(double x,int equalXSortIndex)
		{
			var index = GetPointIndexAmongNearestEqualXPointsAtOrBefore(x).index + 1;

			while(true)
			{
				if(index - 1 >= 0 && x == GetPointAt(index - 1).GetX() && GetPointAt(index - 1).GetEqualXSortIndex() > equalXSortIndex)
				{
					index--;
				}
				else if(index < GetPointCount() && x == GetPointAt(index).GetX() && GetPointAt(index).GetEqualXSortIndex() <= equalXSortIndex)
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
		protected void AdaptPoint(VXPoint point)
		{
			points.Remove(point);

			var index = GetAdaptedIndex(point.GetX(),point.GetEqualXSortIndex());
			points.Insert(index,point);
		}


		public VType GetValue(double x,EvaluationMode evaluationMode = EvaluationMode.normal)
		{
			var index = GetPointIndexOwns(x,evaluationMode);

			if(index >= 0)
			{
				var thisPoint = GetPointAt(index);
				var nextPoint = (index < GetPointCount() - 1) ? GetPointAt(index + 1) : null;

				return thisPoint.GetValue(x,nextPoint);
			}
			else if(GetPointCount() > 0)
			{
				return GetPointAt(0).GetValueBeforeFirst(x);
			}

			return defaultValue;
		}
		public VXCurve<VType> GetMetaCurve(double? virtualLastX = null,double? virtualNextX = null) // 每个点提供[自身x，下一个点x)范围内的meta曲线，因此在交界处会存在x位置重复的点
		{
			if(GetPointCount() > 0)
			{
				if(virtualLastX.HasValue) virtualLastX = Math.Min(virtualLastX.Value,GetPointAt(0).GetX());
				if(virtualNextX.HasValue) virtualNextX = Math.Max(virtualNextX.Value,GetPointAt(GetPointCount() - 1).GetX());
			}

			static bool Validate(VXCurve<VType> curve,double? expectedBegin,double? expectedEnd)
			{
				if(curve.GetPointCount() < ((expectedBegin.HasValue ? 1 : 0) + (expectedEnd.HasValue ? 1 : 0)))
					return false;
				if(expectedBegin.HasValue && curve.GetPointAt(0).GetX() != expectedBegin.Value)
					return false;
				if(expectedEnd.HasValue && curve.GetPointAt(curve.GetPointCount() - 1).GetX() != expectedEnd.Value)
					return false;
				return true;
			}

			VXCurve<VType> mcurve = new(defaultValue);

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

		public double GetHead()
		{
			if(GetPointCount() > 0)return GetPointAt(0).GetX();
			else return 0;
		}
		public double GetTail()
		{
			if(GetPointCount() > 0)return GetPointAt(GetPointCount() - 1).GetX();
			else return 0;
		}
		public double GetLength()
		{
			if(GetPointCount() > 0)return (double)(GetTail() - GetHead());
			else return 0;
		}

		public List<VXPoint> GetPoints()
		{
			return new(points);
		}
		public int GetPointCount()
		{
			return points.Count;
		}
		public bool ContainsPoint(VXPoint point)
		{
			return point != null && points.Contains(point);
		}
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
		public void RemovePoint(VXPoint point)
		{
			ArgumentNullException.ThrowIfNull(point);
			if(!ContainsPoint(point)) throw new ArgumentException("This curve does not contain specified point.");
			UnbindPoint(point);

			points.Remove(point);

			EmitChanged();
		}
		public void ClearPoint()
		{
			foreach(var e in points)
			{
				UnbindPoint(e);
			}
			points.Clear();

			EmitChanged();
		}

		public VXPoint GetPointAt(int index)
		{
			if(index < 0 || index >= GetPointCount()) throw new ArgumentOutOfRangeException(nameof(index));
			return points[index];
		}
		public int IndexOf(VXPoint point)
		{
			return points.IndexOf(point);
		}
		public void RemovePointAt(int index)
		{
			if(index < 0 || index >= points.Count) throw new ArgumentOutOfRangeException(nameof(index));
			RemovePoint(GetPointAt(index));
		}


		public void MergeCurve(VXCurve<VType> curve,bool clonePoint = true)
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

			for(int i = 0;i < curve.GetPointCount();i++)
			{
				var pt = clonePoint ? curve[i].Clone() : curve[i];
				if(!ContainsPoint(pt))
				{
					AddPoint(pt);
				}
			}
		}


		public abstract class VXPoint : Cloneable<VXPoint>
		{
			public VXPoint(){}
			public VXPoint(double x)
			{
				SetX(x);
			}

			public virtual VXPoint Clone()
			{
				var clone = (VXPoint)MemberwiseClone();
				clone.XChanged = null;
				clone.Changed = null;
				return clone;
			}


			double x = 0;
			public double GetX()
			{
				return x;
			}
			public void SetX(double value)
			{
				if(x == value)return;
				x = value;

				XChanged?.Invoke();
				EmitChanged();
			}
			int equalXSortIndex = 0;
			public int GetEqualXSortIndex()
			{
				return equalXSortIndex;
			}
			public void SetEqualXSortIndex(int value)
			{
				if(equalXSortIndex == value)return;
				equalXSortIndex = value;

				XChanged?.Invoke();
				EmitChanged();
			}
			public event Action XChanged;

			bool yieldsSelfX = false;
			public bool GetYieldsSelfX()
			{
				return yieldsSelfX;
			}
			public void SetYieldsSelfX(bool value)
			{
				yieldsSelfX = value;

				EmitChanged();
			}

			public event Action Changed;
			protected void EmitChanged()
			{
				Changed?.Invoke();
			}


			// 当这个点是第一个点时处理其左侧
			public abstract VType GetValueBeforeFirst(double x);
			public abstract VXCurve<VType> GetMetaCurveBeforeFirst(double? virtualLastX = null);
			// 参考元数据曲线
			// 如果virtualLastX不为null，应有与其x位置相同的首点；无论如何应有与当前点x位置相同的末点。同时需要首点与末点时至少应有两个点，即使它们可能x位置相同

			// 处理从这个点到下一个点之间
			public abstract VType GetValue(double x,VXPoint nextPoint);
			public abstract VType GetValue(); // 处于当前x时进行快速求值
			public abstract VXCurve<VType> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null);
			// 参考元数据曲线
			// 无论如何应有与当前点x位置相同的首点；如果nextPoint/virtualNextX不为null，应有与其（优先级按顺序）x位置相同的末点。同时需要首点与末点时至少应有两个点，即使它们可能x位置相同
			
		
		
			public double X {get => GetX(); set => SetX(value);}
			public int EqualXSortIndex {get => GetEqualXSortIndex(); set => SetEqualXSortIndex(value);}
			public bool YieldsSelfX { get => GetYieldsSelfX(); set => SetYieldsSelfX(value); }
		}

		public class ValuedPoint : VXPoint
		{
			public ValuedPoint(){}
			public ValuedPoint(double x,VType value) : base(x)
			{
				SetValue(value);
			}


			VType value = default;
			public void SetValue(VType value)
			{
				this.value = value;
				EmitChanged();
			}

			public override VType GetValueBeforeFirst(double x)
			{
				return value;
			}
			public override VType GetValue(double x,VXPoint nextPoint)
			{
				return value;
			}
			public override VType GetValue()
			{
				return value;
			}

			public override VXCurve<VType> GetMetaCurveBeforeFirst(double? virtualLastX = null)
			{
				var temp = new VXCurve<VType>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				if(virtualLastX.HasValue) temp.AddPoint(new ValuedPoint(virtualLastX.Value,GetValue()));

				return temp;
			}

			public override VXCurve<VType> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null)
			{
				var temp = new VXCurve<VType>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				var nx = nextPoint?.GetX() ?? virtualNextX;
				if(nx.HasValue) temp.AddPoint(new ValuedPoint(nx.Value,GetValue()));

				return temp;
			}


			public VType Value {get => GetValue(); set => SetValue(value);}
		}

		
		public class FunctionPoint : VXPoint
		{
			public FunctionPoint()
			{
				SetEvaluateFunction((double x,VXPoint nextPoint) => default(VType));
				SetEvaluateFunctionBeforeFirst((double x) => default(VType));
			}
			public FunctionPoint(double x,EvaluateFunction evaluateFunction,EvaluateFunctionBeforeFirst evaluateFunctionBeforeFirst) : base(x)
			{
				SetEvaluateFunction(evaluateFunction);
				SetEvaluateFunctionBeforeFirst(evaluateFunctionBeforeFirst);
			}

			public delegate VType EvaluateFunction(double x,VXPoint nextPoint);
			EvaluateFunction evaluateFunction = null;
			public EvaluateFunction GetEvaluateFunction()
			{
				return evaluateFunction;
			}
			public void SetEvaluateFunction(EvaluateFunction value)
			{
				ArgumentNullException.ThrowIfNull(value);
				evaluateFunction = value;
				EmitChanged();
			}

			public delegate VType EvaluateFunctionBeforeFirst(double x);
			EvaluateFunctionBeforeFirst evaluateFunctionBeforeFirst = null;
			public EvaluateFunctionBeforeFirst GetEvaluateFunctionBeforeFirst()
			{
				return evaluateFunctionBeforeFirst;
			}
			public void SetEvaluateFunctionBeforeFirst(EvaluateFunctionBeforeFirst value)
			{
				ArgumentNullException.ThrowIfNull(value);
				evaluateFunctionBeforeFirst = value;
				EmitChanged();
			}

			int metaSamplingCount = 16;
			public int GetMetaSamplingCount()
			{
				return metaSamplingCount;
			}
			public void SetMetaSamplingCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,2);

				if(metaSamplingCount == value)return;

				metaSamplingCount = value;

				EmitChanged();
			}


			public override VType GetValueBeforeFirst(double x)
			{
				return evaluateFunctionBeforeFirst(x);
			}
			public override VType GetValue(double x,VXPoint nextPoint)
			{
				return evaluateFunction(x,nextPoint);
			}
			public override VType GetValue()
			{
				return evaluateFunction(GetX(),null);
			}

			public override VXCurve<VType> GetMetaCurveBeforeFirst(double? virtualLastX = null)
			{
				var temp = new VXCurve<VType>();

				temp.AddPoint(new ValuedPoint(GetX(),GetValue()));

				if(!virtualLastX.HasValue) return temp;

				for(int i = 1;i < GetMetaSamplingCount();i++)
				{
					var x = (double)i / (double)(GetMetaSamplingCount() - 1) * (virtualLastX.Value - GetX()) + GetX();
					temp.AddPoint(new ValuedPoint(x,GetValueBeforeFirst(x)));
				}

				return temp;
			}

			public override VXCurve<VType> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null)
			{
				var temp = new VXCurve<VType>();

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


		public class CurvePoint : ValuedPoint // Todo: 损坏状态，暂不使用
		{
			VXCurve<VType> curve = null;
			public VXCurve<VType> GetCurve()
			{
				return curve;
			}
			public void SetCurve(VXCurve<VType> value)
			{
				if(curve == value)return;
				curve = value;
				EmitChanged();
			}

			bool useValidRange = true;
			double begin = 0;
			double end = 0;
			public bool IsUseValidRange()
			{
				return useValidRange;
			}
			public void SetUseValidRange()
			{
				useValidRange = true;
			}
			public (double begin,double end) GetClip()
			{
				if(useValidRange)
				{
					return (curve.GetHead(),curve.GetTail());
				}
				else
				{
					return (begin,end);
				}
			}
			public void SetClip(double begin,double end)
			{
				useValidRange = false;
				this.begin = begin;
				this.end = end;
			}
			
			VXCurve<VType> RemapCurveX(VXCurve<VType> source,double clipBegin,double clipEnd,double remapBegin,double remapEnd)
			{
				double sLength = clipEnd - clipBegin;
				double rLength = remapEnd - remapBegin;
				
				VXCurve<VType> curve = new();
				for(int i = 0;i < source.GetPointCount();i++)
				{
					var pt = source.GetPointAt(i);
					var rate = (pt.GetX() - clipBegin) / sLength;
					var remapX = remapBegin + rLength * rate;
					pt.Clone();
					pt.SetX(remapX);
					curve.AddPoint(pt);
				}
				
				return curve;
			}


			public override VType GetValue(double x,VXPoint nextPoint)
			{
				return GetMetaCurve(nextPoint).GetValue(x);
			}
			public override VType GetValue()
			{
				return curve.GetValue(GetClip().begin);
			}

			public override VXCurve<VType> GetMetaCurve(VXPoint nextPoint,double? virtualNextX = null)
			{
				return RemapCurveX(
					GetCurve(),
					GetClip().begin,GetClip().end,
					GetX(),nextPoint != null ? nextPoint.GetX() : GetX() + GetCurve().GetLength()
				).GetMetaCurve();
			}
		}


		public VType DefaultValue{
			get => GetDefaultValue();
			set => SetDefaultValue(value);
		}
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
				for(int i = 0;i < GetPointCount();i++)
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
		public class LinearPoint : NXCurve.ValuedPoint
		{
			public LinearPoint(){}
			public LinearPoint(double x,double value) : base(x,value){}

			
			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null || this.GetX() == nextPoint.GetX())return GetValue();

				return GetValue() + (x - this.GetX()) * ((nextPoint.GetValue() - GetValue()) / (nextPoint.GetX() - this.GetX()));
			}

			public override VXCurve<double> GetMetaCurve(NXCurve.VXPoint nextPoint,double? virtualNextX = null)
			{
				if(nextPoint == null) return base.GetMetaCurve(nextPoint,virtualNextX);

				var temp = new NXCurve();

				temp.AddPoint(new LinearPoint(GetX(),GetValue()));
				temp.AddPoint(new LinearPoint(nextPoint.GetX(),nextPoint.GetValue()));
	
				return temp;
			}
		}

		public class BezierPoint : NXCurve.ValuedPoint
		{
			public BezierPoint(){}
			public BezierPoint(double x,double value) : base(x,value){}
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

			public double GetInHandleX()
			{
				return inHandleX;
			}
			public void SetInHandleX(double value)
			{
				if(inHandleX == value)return;
				inHandleX = value;
				EmitChanged();
			}

			public double GetInHandleY()
			{
				return inHandleY;
			}
			public void SetInHandleY(double value)
			{
				if(inHandleY == value)return;
				inHandleY = value;
				EmitChanged();
			}

			public double GetOutHandleX()
			{
				return outHandleX;
			}
			public void SetOutHandleX(double value)
			{
				if(outHandleX == value)return;
				outHandleX = value;
				EmitChanged();
			}

			public double GetOutHandleY()
			{
				return outHandleY;
			}
			public void SetOutHandleY(double value)
			{
				if(outHandleY == value)return;
				outHandleY = value;
				EmitChanged();
			}

			public int GetInterpolationCount()
			{
				return interpolationCount;
			}
			public void SetInterpolationCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,1);

				if(interpolationCount == value)return;
				interpolationCount = value;
				EmitChanged();
			}


			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null)return GetValue();

				return GetMetaCurve(nextPoint).GetValue(x);
			}
		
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
		
		
			public double InHandleX {get => GetInHandleX(); set => SetInHandleX(value);}
			public double InHandleY {get => GetInHandleY(); set => SetInHandleY(value);}
			public double OutHandleX {get => GetOutHandleX(); set => SetOutHandleX(value);}
			public double OutHandleY {get => GetOutHandleY(); set => SetOutHandleY(value);}
			public int InterpolationCount {get => GetInterpolationCount(); set => SetInterpolationCount(value);}
		}

		public class EasingPoint : NXCurve.ValuedPoint
		{
			public EasingPoint()
			{
				Init();
			}
			public EasingPoint(double x,double value) : base(x,value)
			{
				Init();
			}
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


			EasingType easingType = EasingType.sine;
			public EasingType GetEasingType()
			{
				return easingType;
			}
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

			EasingDirection easingDirection = EasingDirection.nIn;
			public EasingDirection GetEasingDirection()
			{
				return easingDirection;
			}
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
			public int GetMetaSamplingCount()
			{
				return metaSamplingCount;
			}
			public void SetMetaSamplingCount(int value)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(value,2);

				if(metaSamplingCount == value)return;

				metaSamplingCount = value;

				EmitChanged();
			}


			public enum EasingType
			{
				sine,
				quad,
				cubic,
				quart,
				quint,
				expo,
				circ,
				back,
				elastic,
				bounce
			}
			public enum EasingDirection
			{
				nIn,
				nOut,
				inOut,
			}

			static EasingHandler GetEasingHandler(EasingType type)
			{
				switch(type)
				{
					case EasingType.sine : return new SineEasingHandler();
					case EasingType.quad : return new QuadEasingHandler();
					case EasingType.cubic : return new CubicEasingHandler();
					case EasingType.quart : return new QuartEasingHandler();
					case EasingType.quint : return new QuintEasingHandler();
					case EasingType.expo : return new ExpoEasingHandler();
					case EasingType.circ : return new CircEasingHandler();
					case EasingType.back : return new BackEasingHandler();
					case EasingType.elastic : return new ElasticEasingHandler();
					case EasingType.bounce : return new BounceEasingHandler();
				}
				return null;
			}
			static Func<double,double> GetEasingFunc(EasingHandler easingHandler,EasingDirection direction)
			{
				if(easingHandler == null) return null;

				switch(direction)
				{
					case EasingDirection.nIn : return easingHandler.GetValueIn;
					case EasingDirection.nOut : return easingHandler.GetValueOut;
					case EasingDirection.inOut : return easingHandler.GetValueInOut;
				}
				return null;
			}


			EasingHandler easingHandler = null;
			Func<double,double> easingFunc = null;

			public override double GetValue(double x,NXCurve.VXPoint nextPoint)
			{
				if(nextPoint == null || this.GetX() == nextPoint.GetX())return GetValue();

				return GetValue() + easingFunc((x - GetX()) / (nextPoint.GetX() - GetX())) * (nextPoint.GetValue() - GetValue());
			}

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


			public EasingType PEasingType {get => GetEasingType(); set => SetEasingType(value);}
			public EasingDirection PEasingDirection {get => GetEasingDirection(); set => SetEasingDirection(value);}
			public int MetaSamplingCount {get => GetMetaSamplingCount(); set => SetMetaSamplingCount(value);}
		}
	}
}
