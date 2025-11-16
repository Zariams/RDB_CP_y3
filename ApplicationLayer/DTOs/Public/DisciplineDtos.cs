using System.Collections.Generic;

namespace ApplicationLayer.DTOs.Public;

public sealed class DisciplineListItemDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ControlType { get; init; } = string.Empty;
}

public sealed class DisciplineDetailDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ControlType { get; init; } = string.Empty;
    public IReadOnlyList<TopicOutlineDto>? Topics { get; init; }
}

public sealed class TopicOutlineDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public byte OrderNumber { get; init; }
}

public sealed class PagedResultDto<T>
{
    public IReadOnlyList<T> Items { get; init; } = new List<T>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}


