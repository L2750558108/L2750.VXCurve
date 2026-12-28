using System.Collections.Generic;
using System.Collections;
using System;

namespace L2750.General;

public class BiList<T> : IList<T>,IList
{
	public BiList() {}
	public BiList(int capacity)
	{
		items = new(capacity);
		itemIndexes = new(capacity);
	}
	public BiList(IEnumerable<T> collection)
	{
		ArgumentNullException.ThrowIfNull(collection);

		foreach(var e in collection)
		{
			Add(e);
		}
	}


	List<T> items = new();
	Dictionary<T,int> itemIndexes = new();

	static bool IsCompatibleObject(object value)
	{
		if(value is T) return true;
		if(value is null) return default(T) is null;
		return false;
	}

	static void VerifyValueType(object value)
	{
		if(IsCompatibleObject(value)) return;
		throw new ArgumentException($"The value \"{value}\" is not of type \"{typeof(T)}\" and cannot be used in this generic collection.",nameof(value));
	}

	void SlideIndexes(int from,int to,int offset)
	{
		for(int i = from;i <= to;i++)
		{
			var item = items[i];
			if(item is null) continue;
			if(!itemIndexes.TryGetValue(item,out int currentIndex))
			{
				throw new InvalidOperationException("BiList index map is out of sync.");
			}
			itemIndexes[item] = currentIndex + offset;
		}
	}

	void RemoveAtCore(int index)
	{
		if((uint)index >= (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index));

		var item = items[index];
		if(item is not null && (!itemIndexes.TryGetValue(item,out int mappedIndex) || mappedIndex != index))
		{
			throw new InvalidOperationException("BiList index map is out of sync.");
		}

		SlideIndexes(index + 1,items.Count - 1,-1);
		items.RemoveAt(index);
		if(item is not null)
		{
			itemIndexes.Remove(item);
		}
	}

	public T this[int index]
	{
		get => items[index];
		set
		{
			if((uint)index >= (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index));

			var oldItem = items[index];
			if(ReferenceEquals(oldItem,value)) return;

			if(value is not null)
			{
				int existingIndex = IndexOf(value);
				if(existingIndex >= 0 && existingIndex != index)
				{
					throw new ArgumentException("Item is already in this list.",nameof(value));
				}
			}

			if(oldItem is not null && !itemIndexes.Remove(oldItem))
			{
				throw new InvalidOperationException("BiList index map is out of sync.");
			}
			if(value is not null)
			{
				try
				{
					itemIndexes.Add(value,index);
				}
				catch
				{
					if(oldItem is not null) itemIndexes.Add(oldItem,index);
					throw;
				}
			}
			items[index] = value;
		}
	}
	object IList.this[int index]
	{
		get => this[index];
		set
		{
			VerifyValueType(value);
			this[index] = (T)value;
		}
	}

	public int Count => items.Count;

	public bool IsReadOnly => ((ICollection<T>)items).IsReadOnly;

	public bool IsFixedSize => ((IList)items).IsFixedSize;

	public bool IsSynchronized => ((ICollection)items).IsSynchronized;

	public object SyncRoot => ((ICollection)items).SyncRoot;

	public void Add(T item)
	{
		Insert(Count,item);
	}

	int IList.Add(object value)
	{
		VerifyValueType(value);
		Add((T)value);
		return Count - 1;
	}

	public void Clear()
	{
		items.Clear();
		itemIndexes.Clear();
	}

	public bool Contains(T item)
	{
		if(item is null) return items.IndexOf(item) >= 0;
		return itemIndexes.ContainsKey(item);
	}

	bool IList.Contains(object value)
	{
		return IsCompatibleObject(value) && Contains((T)value);
	}

	public void CopyTo(T[] array,int arrayIndex)
	{
		items.CopyTo(array,arrayIndex);
	}

	void ICollection.CopyTo(Array array,int index)
	{
		((ICollection)items).CopyTo(array,index);
	}

	public IEnumerator<T> GetEnumerator()
	{
		return items.GetEnumerator();
	}

	public int IndexOf(T item)
	{
		if(item is null) return items.IndexOf(item);
		return itemIndexes.TryGetValue(item,out int index) ? index : -1;
	}

	int IList.IndexOf(object value)
	{
		return IsCompatibleObject(value) ? IndexOf((T)value) : -1;
	}

	public void Insert(int index,T item)
	{
		if((uint)index > (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index));
		if(item is not null && itemIndexes.ContainsKey(item)) throw new ArgumentException("Item is already in this list.",nameof(item));

		items.Insert(index,item);
		if(item is not null)
		{
			try
			{
				itemIndexes.Add(item,index);
			}
			catch
			{
				items.RemoveAt(index);
				throw;
			}
		}
		SlideIndexes(index + 1,items.Count - 1,1);
	}

	void IList.Insert(int index,object value)
	{
		VerifyValueType(value);
		Insert(index,(T)value);
	}

	public bool Remove(T item)
	{
		int index = IndexOf(item);
		if(index < 0) return false;
		RemoveAtCore(index);
		return true;
	}

	void IList.Remove(object value)
	{
		if(IsCompatibleObject(value))
		{
			Remove((T)value);
		}
	}

	public void RemoveAt(int index)
	{
		RemoveAtCore(index);
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return ((IEnumerable)items).GetEnumerator();
	}
}
