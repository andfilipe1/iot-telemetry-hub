using System.Diagnostics.CodeAnalysis;

namespace TelemetryHub.Domain.Common;

/// <summary>
/// Representa parâmetros de paginação consistentes entre API e consultas internas.
/// </summary>
public sealed record Pagination
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 500;

    private Pagination(int pageNumber, int pageSize)
    {
        PageNumber = pageNumber;
        PageSize = pageSize;
        Offset = (pageNumber - 1) * pageSize;
    }

    public int PageNumber { get; }

    public int PageSize { get; }

    public int Offset { get; }

    public static Pagination Create(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), pageNumber, "PageNumber deve ser >= 1.");
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "PageSize deve ser >= 1.");
        }

        var sanitizedSize = Math.Min(pageSize, MaxPageSize);

        return new Pagination(pageNumber, sanitizedSize);
    }

    public static Pagination Default() => new(1, DefaultPageSize);

    public Pagination WithPage(int pageNumber) => Create(pageNumber, PageSize);

    public Pagination WithPageSize(int pageSize) => Create(PageNumber, pageSize);

    public override string ToString() => $"Page {PageNumber} (Size {PageSize}, Offset {Offset})";
}

public sealed record PagedResult<T>(
    IReadOnlyCollection<T> Items,
    long TotalItems,
    Pagination Pagination)
{
    public static PagedResult<T> Empty(Pagination pagination) =>
        new List<T>(capacity: 0).AsReadOnlyResult(pagination, 0);
}

internal static class PaginationExtensions
{
    public static PagedResult<T> AsReadOnlyResult<T>(
        this IReadOnlyCollection<T> items,
        Pagination pagination,
        long total)
        => new(items, total, pagination);

    [return: NotNullIfNotNull(nameof(source))]
    public static IReadOnlyCollection<T>? AsReadOnlyCollection<T>(this IEnumerable<T>? source)
        => source switch
        {
            null => null,
            IReadOnlyCollection<T> readOnly => readOnly,
            _ => source.ToArray()
        };
}

