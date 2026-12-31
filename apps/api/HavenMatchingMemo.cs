namespace Conflumix.Api;

/// <summary>Sequential, bounded evaluation-local memoization. Failures/cancellation are never cached.</summary>
internal sealed class HavenMatchingMemo
{
    private readonly Dictionary<(string Kind,string Key),object?> values = [];
    internal async Task<T> Get<T>((string Kind,string Key) key, Func<Task<T>> load, Func<T,bool>? retain=null)
    {
        if(values.TryGetValue(key,out var value)) return (T)value!;
        var loaded = await load();
        if(values.Count<256 && key.Key.Length<=32768 && (retain is null || retain(loaded))) values.Add(key,loaded);
        return loaded;
    }
}
