namespace L2750.VXCurve;

public interface Cloneable<T> where T : Cloneable<T>
{
	public T Clone();
}