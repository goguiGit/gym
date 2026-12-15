namespace GymMarket.Application.Models;

public record PagedList<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
