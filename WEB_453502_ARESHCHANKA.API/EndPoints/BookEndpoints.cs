using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.API.Services;
using WEB_453502_ARESHCHANKA.API.UseCases;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.API.EndPoints
{
    public static class BookEndpoints
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static void MapBookEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/books")
                .WithTags(nameof(Book))
                .DisableAntiforgery();

            group.MapGet("/{id:int}", GetBookById)
                .WithName("GetBookById")
                .RequireAuthorization();

            group.MapPut("/{id:int}", UpdateBook)
                .WithName("UpdateBook")
                .RequireAuthorization("admin");

            group.MapDelete("/{id:int}", DeleteBook)
                .WithName("DeleteBook")
                .RequireAuthorization("admin");
        }

        private static async Task<IResult> GetBookById(int id, AppDbContext db)
        {
            return await db.Books.FindAsync(id) is Book book
                ? TypedResults.Ok(book)
                : TypedResults.NotFound();
        }

        private static async Task<IResult> UpdateBook(
            int id,
            [FromForm] string? book,
            [FromForm] IFormFile? file,
            AppDbContext db,
            IMediator mediator,
            HybridCache cache,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(book))
            {
                return TypedResults.BadRequest("Book data is required");
            }

            Book? inputBook;

            try
            {
                inputBook = JsonSerializer.Deserialize<Book>(book, JsonOptions);
            }
            catch (JsonException)
            {
                return TypedResults.BadRequest("Invalid book data");
            }

            if (inputBook is null)
            {
                return TypedResults.BadRequest("Invalid book data");
            }

            if (string.IsNullOrWhiteSpace(inputBook.Name)
                || string.IsNullOrWhiteSpace(inputBook.Author)
                || inputBook.Price <= 0)
            {
                return TypedResults.BadRequest("Name, author and price are required");
            }

            if (file is not null && !ImageFileValidator.IsValid(file))
            {
                return TypedResults.BadRequest("Only image files are allowed");
            }

            if (!await db.Categories.AnyAsync(c => c.Id == inputBook.CategoryId))
            {
                return TypedResults.BadRequest("No such category");
            }

            var existingBook = await db.Books.FindAsync(id);
            if (existingBook is null)
            {
                return TypedResults.NotFound();
            }

            var previousImage = existingBook.Image;

            if (file is not null)
            {
                existingBook.Image = await mediator.Send(new SaveImage(file));
                existingBook.MimeType = ImageFileValidator.GetMimeType(file);
            }

            existingBook.Name = inputBook.Name;
            existingBook.Author = inputBook.Author;
            existingBook.Description = inputBook.Description ?? string.Empty;
            existingBook.Price = inputBook.Price;
            existingBook.CategoryId = inputBook.CategoryId;

            await db.SaveChangesAsync();

            if (file is not null && !string.IsNullOrWhiteSpace(previousImage))
            {
                await mediator.Send(new DeleteImage(previousImage));
            }

            await cache.RemoveByTagAsync("books", cancellationToken);

            return TypedResults.NoContent();
        }

        private static async Task<IResult> DeleteBook(
            int id,
            AppDbContext db,
            IMediator mediator,
            HybridCache cache,
            CancellationToken cancellationToken)
        {
            if (await db.Books.FindAsync(id) is not Book book)
            {
                return TypedResults.NotFound();
            }

            var image = book.Image;

            db.Books.Remove(book);
            await db.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(image))
            {
                await mediator.Send(new DeleteImage(image));
            }

            await cache.RemoveByTagAsync("books", cancellationToken);

            return TypedResults.NoContent();
        }
    }
}
