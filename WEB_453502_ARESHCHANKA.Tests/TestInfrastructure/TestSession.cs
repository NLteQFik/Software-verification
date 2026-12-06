using System.Text;
using Microsoft.AspNetCore.Http;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

/// <summary>
/// Простая реализация ISession для модульных тестов SessionCart.
/// </summary>
public sealed class TestSession : ISession
{
    private readonly Dictionary<string, byte[]> _store = new(StringComparer.Ordinal);

    public bool IsAvailable => true;

    public string Id { get; } = Guid.NewGuid().ToString("N");

    public IEnumerable<string> Keys => _store.Keys;

    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public bool TryGetValue(string key, out byte[] value)
    {
        if (_store.TryGetValue(key, out var stored))
        {
            value = stored;
            return true;
        }

        value = null!;
        return false;
    }

    public void Set(string key, byte[] value) => _store[key] = value;

    public void Remove(string key) => _store.Remove(key);

    public void Clear() => _store.Clear();

    public string? GetString(string key)
    {
        return TryGetValue(key, out var value)
            ? Encoding.UTF8.GetString(value)
            : null;
    }
}
