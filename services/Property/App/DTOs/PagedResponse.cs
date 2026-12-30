namespace Property.App.DTOs;

/// <summary>One page of a list.</summary>
public sealed class PagedResponse<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>This page, from 1.</summary>
    public required int Page { get; init; }

    public required int PageSize { get; init; }

    /// <summary>How many items match in total.</summary>
    public required int TotalCount { get; init; }

    /// <summary>How many pages there are (0 when nothing matches).</summary>
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}
