using MediatR;
using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;

namespace WEB_453502_ARESHCHANKA.API.UseCases
{
    public sealed record GetListOfBooks(
        string? CategoryNormalizedName,
        int PageNo = 1,
        int PageSize = 3) : IRequest<ResponseData<ListModel<Book>>>;

    public class GetListOfBooksHandler(AppDbContext db)
        : IRequestHandler<GetListOfBooks, ResponseData<ListModel<Book>>>
    {
        private readonly int _maxPageSize = 20;

        public async Task<ResponseData<ListModel<Book>>> Handle(
            GetListOfBooks request,
            CancellationToken cancellationToken)
        {
            var pageSize = Math.Clamp(request.PageSize, 1, _maxPageSize);
            var pageNo = Math.Max(request.PageNo, 1);

            var query = db.Books.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.CategoryNormalizedName))
            {
                query = query.Where(b => b.Category != null
                    && b.Category.NormalizedName == request.CategoryNormalizedName);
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
