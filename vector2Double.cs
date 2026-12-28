using System;

namespace L2750.General
{
	public struct Vector2Double : IEquatable<Vector2Double>
	{
		public double X;
		public double Y;

		public Vector2Double(double x,double y)
		{
			X = x;
			Y = y;
		}
		public Vector2Double(double value)
		{
			X = value;
			Y = value;
		}

		public static Vector2Double Zero => new(0,0);
		public static Vector2Double One => new(1,1);

		public static Vector2Double operator +(Vector2Double a,Vector2Double b) => new(a.X + b.X,a.Y + b.Y);
		public static Vector2Double operator -(Vector2Double a,Vector2Double b) => new(a.X - b.X,a.Y - b.Y);
		public static Vector2Double operator -(Vector2Double v) => new(-v.X,-v.Y);
		public static Vector2Double operator *(Vector2Double v,double s) => new(v.X * s,v.Y * s);
		public static Vector2Double operator *(double s,Vector2Double v) => new(v.X * s,v.Y * s);
		public static Vector2Double operator /(Vector2Double v,double s) => new(v.X / s,v.Y / s);
		public static Vector2Double operator *(Vector2Double a,Vector2Double b) => new(a.X * b.X,a.Y * b.Y);
		public static Vector2Double operator /(Vector2Double a,Vector2Double b) => new(a.X / b.X,a.Y / b.Y);

		public static bool operator ==(Vector2Double a,Vector2Double b) => a.X == b.X && a.Y == b.Y;
		public static bool operator !=(Vector2Double a,Vector2Double b) => !(a == b);

		public double Length => Math.Sqrt(X * X + Y * Y);
		public double LengthSquared => X * X + Y * Y;

		public Vector2Double Normalized()
		{
			var length = Length;
			return length == 0 ? Zero : this / length;
		}
		public double DistanceTo(Vector2Double other) => (this - other).Length;
		public double DistanceSquaredTo(Vector2Double other) => (this - other).LengthSquared;
		public double Dot(Vector2Double other) => X * other.X + Y * other.Y;
		public double Cross(Vector2Double other) => X * other.Y - Y * other.X;
		public double Angle() => Math.Atan2(Y,X);
		public double AngleTo(Vector2Double other) => Math.Atan2(Cross(other),Dot(other));

		public static Vector2Double Lerp(Vector2Double a,Vector2Double b,double t) => new(a.X + (b.X - a.X) * t,a.Y + (b.Y - a.Y) * t);
		public static Vector2Double Min(Vector2Double a,Vector2Double b) => new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y));
		public static Vector2Double Max(Vector2Double a,Vector2Double b) => new(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
		public Vector2Double Clamp(Vector2Double min,Vector2Double max) => new(Math.Clamp(X,min.X,max.X),Math.Clamp(Y,min.Y,max.Y));
		public Vector2Double Abs() => new(Math.Abs(X),Math.Abs(Y));

		public bool Equals(Vector2Double other) => X == other.X && Y == other.Y;
		public override bool Equals(object obj) => obj is Vector2Double other && Equals(other);
		public override int GetHashCode() => HashCode.Combine(X,Y);
		public override string ToString() => "(" + X + ", " + Y + ")";

		public void Deconstruct(out double x,out double y)
		{
			x = X;
			y = Y;
		}
	}
}
