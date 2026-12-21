using Assinaturas.Domain.Common;

namespace Assinaturas.Infrastructure.Repositories;

internal static class CursorPagination
{
    public const int MaxPageSize = 100;

    public static int ClampPageSize(int pageSize)
        => pageSize is < 1 ? 10 : Math.Min(pageSize, MaxPageSize);

    public static (IReadOnlyList<T> Items, string? NextCursor) Apply<T>(
        IReadOnlyList<T> rows,
        int pageSize,
        Func<T, string> keySelector,
        Func<T, Guid> idSelector,
        string? cursorKey,
        Guid cursorId)
    {
        IEnumerable<T> query = rows;

        if (cursorKey is not null)
        {
            query = query.SkipWhile(x =>
            {
                var key = keySelector(x);
                var cmp = string.CompareOrdinal(key, cursorKey);
                return cmp < 0 || (cmp == 0 && idSelector(x).CompareTo(cursorId) <= 0);
            });
        }

        var page = query.Take(pageSize + 1).ToList();
        var hasMore = page.Count > pageSize;
        var items = hasMore ? page.Take(pageSize).ToList() : page;

        var nextCursor = hasMore && items.Count > 0
            ? CursorCodec.Encode(keySelector(items[^1]), idSelector(items[^1]))
            : null;

        return (items, nextCursor);
    }
}
