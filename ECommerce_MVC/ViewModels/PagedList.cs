using Microsoft.EntityFrameworkCore;

namespace ECommerce_MVC.ViewModels;

// Informations utilisées par la vue partielle _Pagination.
public class PaginationInfo
{
    public int PageNumber { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}

// Une page de résultats, commune à toutes les listes du site.
public class PagedList<T> : PaginationInfo
{
    public List<T> Items { get; set; } = [];

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> query, int pageNumber, int pageSize)
    {
        int totalCount = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        int validPage = Math.Clamp(pageNumber, 1, totalPages);

        return new PagedList<T>
        {
            Items = await query.Skip((validPage - 1) * pageSize).Take(pageSize).ToListAsync(),
            PageNumber = validPage,
            TotalPages = totalPages,
            TotalCount = totalCount
        };
    }
}
