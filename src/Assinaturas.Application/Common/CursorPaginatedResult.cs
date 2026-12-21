namespace Assinaturas.Application.Common;

public sealed record CursorPaginatedResult<T>(
    IReadOnlyList<T> Items,
    string? NextCursor);
