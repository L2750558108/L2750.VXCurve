namespace L2750.General;

public interface Cloneable<T> where T : Cloneable<T>
{
	public T Clone();
}