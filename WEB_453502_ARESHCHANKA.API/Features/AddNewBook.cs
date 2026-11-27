using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_ARESHCHANKA.API.Abstractions;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.API.Services;
using WEB_453502_ARESHCHANKA.API.UseCases;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.API.Features
{
    public static class AddNewBook
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public sealed record RequestDTO(
            string Name,
            string Author,
            string Description,
            decimal Price,
            int CategoryId);

        public class RequestValidator : AbstractValidator<RequestDTO>
        {
            public RequestValidator()
            {
                RuleFor(r => r.Name)
                    .NotEmpty()
                    .MaximumLength(100);
                RuleFor(r => r.Author)
                    .NotEmpty()
                    .MaximumLength(100);
                RuleFor(r => r.Description)
                    .NotEmpty();
                RuleFor(r => r.Price)
                    .GreaterThan(0);
                RuleFor(r => r.CategoryId)
                    .GreaterThan(0);
            }
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapPost("/api/books", Handler)
                    .DisableAntiforgery()
                    .WithName("CreateBook")
                    .WithTags("Books")
                    .RequireAuthorization("admin");
            }
        }

        public static async Task<IResult> Handler(
            [FromForm] string? book,
            [FromForm] IFormFile? file,
            AppDbContext db,
            IValidator<RequestDTO> validator,
            IMediator mediator,
            HybridCache cache,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(book))
            {
                return TypedResults.BadRequest("Book data is required");
            }

            RequestDTO? request;

            try
            {
                request = JsonSerializer.Deserialize<RequestDTO>(book, JsonOptions);
            }
            catch (JsonException)
            {
                return TypedResults.BadRequest("Invalid book data");
            }

            if (request is null)
            {
                return TypedResults.BadRequest("Invalid book data");
            }

            if (file is not null && !ImageFileValidator.IsValid(file))
            {
                return TypedResults.BadRequest("Only image files are allowed");
            }

            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return TypedResults.BadRequest(validationResult.Errors.Select(e => e.ErrorMessage));
            }

            if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            {
                return TypedResults.BadRequest("No such category");
            }

            var newBook = new Book
            {
                Name = request.Name,
                Author = request.Author,
                Description = request.Description,
                Price = request.Price,
                CategoryId = request.CategoryId
            };

            if (file is not null)
            {
                newBook.Image = await mediator.Send(new SaveImage(file));
                newBook.MimeType = ImageFileValidator.GetMimeType(file);
            }

            db.Books.Add(newBook);
            await db.SaveChangesAsync();
            await cache.RemoveByTagAsync("books", cancellationToken);

            return TypedResults.Created($"/api/books/{newBook.Id}", newBook);
        }
    }
}
