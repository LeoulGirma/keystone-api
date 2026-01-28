using Microsoft.EntityFrameworkCore;

namespace Keystone.Api.Features.Shared;

public static class QueryableExtensions
{
    public static IQueryable<T> OrderById<T>(this IQueryable<T> queryable) where T : class
    {
        return queryable.OrderBy(x => EF.Property<Guid>(x!, "Id"));
    }

    public static IQueryable<T> OrderByIdDescending<T>(this IQueryable<T> queryable) where T : class
    {
        return queryable.OrderByDescending(x => EF.Property<Guid>(x!, "Id"));
    }
}
