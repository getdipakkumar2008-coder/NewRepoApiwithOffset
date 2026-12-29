namespace PostsManagement.Application.Common;

public sealed record PaginationMetadata(
    int Offset, int Limit, int TotalRecords, bool HasNextPage, bool HasPreviousPage);

public sealed record PagedResponse<T>(IReadOnlyList<T> Data, PaginationMetadata Pagination)
{
    public static PagedResponse<T> Create(IReadOnlyList<T> data, int offset, int limit, int totalRecords) =>
        new(data, new PaginationMetadata(
            offset,
            limit,
            totalRecords,
            // long: offset + count must not overflow near int.MaxValue
            HasNextPage: (long)offset + data.Count < totalRecords,
            HasPreviousPage: offset > 0 && totalRecords > 0));
}
