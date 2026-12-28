public interface Cloneable<T> where T : Cloneable<T>
{
	public T Clone();
}