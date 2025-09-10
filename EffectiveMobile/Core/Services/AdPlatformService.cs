using EffectiveMobile.Core.Abstractions;
using System.Collections.Immutable;

namespace EffectiveMobile.Core.Services;


public sealed class AdPlatformService : IAdPlatformService
{
    // Индекс: "локация" -> отсортированный массив площадок, явно покрывающих эту локацию
    private ImmutableDictionary<string, string[]> _index = ImmutableDictionary<string, string[]>.Empty
        .WithComparers(StringComparer.Ordinal);

    public async Task LoadAsync(Stream input)
    {
        var dict = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        using var reader = new StreamReader(input, leaveOpen: true);
        string? line;
        int lineNumber = 0;

        while ((line = await reader.ReadLineAsync()) is not null)
        {
            lineNumber++;
            line = line.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

            // Формат: "Name:loc1,loc2,..."
            var parts = line.Split(':', 2);
            if (parts.Length != 2) continue;

            var site = parts[0].Trim();
            if (string.IsNullOrWhiteSpace(site)) continue;

            var locPart = parts[1];
            var locations = locPart.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var locRaw in locations)
            {
                var loc = NormalizeLocation(locRaw);
                if (loc is null) continue;

                if (!dict.TryGetValue(loc, out var set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    dict[loc] = set;
                }

                set.Add(site);
            }
        }

        var newIndex = dict.ToImmutableDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            StringComparer.Ordinal
        );

        Interlocked.Exchange(ref _index, newIndex);
    }

    public IReadOnlyCollection<string> Find(string location)
    {
        var loc = NormalizeLocation(location) ?? "/";
        var result = new HashSet<string>(StringComparer.Ordinal);

        foreach (var prefix in EnumeratePrefixes(loc))
        {
            if (_index.TryGetValue(prefix, out var sites))
            {
                foreach (var s in sites) result.Add(s);
            }
        }

        // Вернём отсортированный список, чтобы ответ был детерминированным
        return result.OrderBy(x => x, StringComparer.Ordinal).ToArray();
    }

    private static IEnumerable<string> EnumeratePrefixes(string loc)
    {
        // /ru/svrd/revda -> "/ru/svrd/revda", "/ru/svrd", "/ru"
        if (loc == "/")
        {
            yield return "/";
            yield break;
        }

        var current = loc;
        while (true)
        {
            yield return current;

            var lastSlash = current.LastIndexOf('/');
            if (lastSlash <= 0) break;

            // аналог current.Substring(0, lastSlash).
            current = current[..lastSlash];
            if (current.Length == 0)
            {
                yield return "/";
                yield break;
            }
        }
    }

    private static string? NormalizeLocation(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var str = input.Trim();

        if (!str.StartsWith('/'))
        { 
            str = "/" + str;
        }

        // Удаляем хвостовой слэш, кроме корня
        if (str.Length > 1 && str.EndsWith('/'))
        { 
            str = str.TrimEnd('/');
        }

        // Схлопываем двойные слэши
        while (str.Contains("//", StringComparison.Ordinal))
        {
            str = str.Replace("//", "/", StringComparison.Ordinal);
        }

        return str;
    }
}