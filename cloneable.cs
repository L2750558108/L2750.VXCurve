namespace L2750.VXCurve;

public interface ICloneable<T> where T : ICloneable<T>
{
	public T Clone();
}