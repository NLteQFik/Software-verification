using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_ARESHCHANKA.API.Abstractions;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;

namespace WEB_453502_ARESHCHANKA.API.Features
{
    public static class GetAllBooks
    {
        private const int MaxPageSize = 20;

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("/api/books/{category:alpha?}", Handler)
                    .WithName("GetAllBooks")
                    .WithTags("Books")
                    .RequireAuthorization();
            }
        }

        public static async Task<IResult> Handler(
            AppDbContext db,
            HybridCache cache,
            string? category,
            int pageNo = 1,
            int pageSize = 3,
            CancellationToken cancellationToken = default)
        {
            pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
            pageNo = Math.Max(pageNo, 1);

            var cacheKey = $"books_{category ?? "all"}_{pageNo}_{pageSize}";

            var response = await cache.GetOrCreateAsync(
                cacheKey,
                async token => await GetBooksAsync(
                    db,
                    category,
                    pageNo,
                    pageSize,
                    token),
                options: new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(1),
                    LocalCacheExpiration = TimeSpan.FromSeconds(30)
                },
                tags: new[] { "books" },
                cancellationToken: cancellationToken);

            return TypedResults.Ok(response);
        }

        private static async Task<ResponseData<ListModel<Book>>> GetBooksAsync(
            AppDbContext db,
            string? category,
            int pageNo,
            int pageSize,
            CancellationToken cancellationToken)
        {
            var query = db.Books.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(b => b.Category != null
                    && b.Category.NormalizedName == category);
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            if (totalPages > 0 && pageNo > totalPages)
            {
                return ResponseData<ListModel<Book>>.Error("Страница не найдена");
            }

            var items = await query
                .OrderBy(b => b.Id)
                .Skip((pageNo - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var listModel = new ListModel<Book>
            {
                Items = items,
                CurrentPage = pageNo,
                TotalPages = totalPages
            };

            return ResponseData<ListModel<Book>>.Success(listModel);
        }
    }
}
