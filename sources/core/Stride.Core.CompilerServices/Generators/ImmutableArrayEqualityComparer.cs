using System.Collections.Immutable;

namespace Stride.Core.CompilerServices.Generators;

internal sealed class ImmutableArrayEqualityComparer<T> : IEqualityComparer<ImmutableArray<T>>
{
    public static readonly ImmutableArrayEqualityComparer<T> Instance = new();
    public bool Equals(ImmutableArray<T> x, ImmutableArray<T> y)
    {
        if (x.Length != y.Length)
            return false;
        for (int i = 0; i < x.Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(x[i], y[i]))
                return false;
        }
        return true;
    }

    public int GetHashCode(ImmutableArray<T> obj)
    {
        unchecked
        {
            int hash = 17;
            foreach (var item in obj)
            {
                hash = hash * 31 + EqualityComparer<T>.Default.GetHashCode(item);
            }
            return hash;
        }
    }
}
