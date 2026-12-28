namespace L2750.VXCurve;

/// <summary>
/// Defines a factory for creating clones of the implementing type.
/// </summary>
/// <typeparam name="T">The type that can create clones of itself.</typeparam>
public interface ICloneable<T> where T : ICloneable<T>
{
	/// <summary>
	/// Creates a clone of the current instance.
	/// </summary>
	/// <returns>A cloned instance of type <typeparamref name="T"/>.</returns>
	public T Clone();
}