using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.API.Data;
using WEB_453502_ARESHCHANKA.API.UseCases;
using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.Domain.Models;

namespace WEB_453502_ARESHCHANKA.Tests
{
    public class GetListOfBooksHandlerTests
    {
        [Fact]
        public async Task Handler_ReturnsFirstPageOfThreeItems()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.NotNull(result.Data);
                Assert.Equal(1, result.Data.CurrentPage);
                Assert.Equal(3, result.Data.Items.Count);
                Assert.Equal(3, result.Data.TotalPages);
                Assert.Equal("Book 0", result.Data.Items[0].Name);
            }
        }

        [Fact]
        public async Task Handler_ReturnsRequestedPage()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null, 2, 3),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.NotNull(result.Data);
                Assert.Equal(2, result.Data.CurrentPage);
                Assert.Equal(3, result.Data.Items.Count);
                Assert.Equal("Book 3", result.Data.Items[0].Name);
            }
        }

        [Fact]
        public async Task Handler_FiltersByCategory()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks("fantasy", 1, 3),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.NotNull(result.Data);
                Assert.Equal(2, result.Data.TotalPages);
                Assert.All(result.Data.Items, book => Assert.Equal(1, book.CategoryId));
            }
        }

        [Theory]
        [InlineData(3, 3)]
        [InlineData(100, 20)]
        public async Task Handler_LimitsPageSize(int requestedPageSize, int expectedCount)
        {
            var (context, connection) = CreateContext(25, 25);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null, 1, requestedPageSize),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.NotNull(result.Data);
                Assert.Equal(expectedCount, result.Data.Items.Count);
            }
        }

        [Fact]
        public async Task Handler_ReturnsError_WhenPageExceedsTotalPages()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null, 99, 3),
                    CancellationToken.None);

                Assert.False(result.Successfull);
                Assert.NotNull(result.ErrorMessage);
            }
        }

        [Fact]
        public async Task Handler_EmptyDatabase_ReturnsEmptyPage()
        {
            var (context, connection) = CreateContext(0, 0);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.NotNull(result.Data);
                Assert.Empty(result.Data.Items);
                Assert.Equal(0, result.Data.TotalPages);
            }
        }

        [Fact]
        public async Task Handler_PageNoLessThanOne_ClampsToFirstPage()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null, 0, 3),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.Equal(1, result.Data!.CurrentPage);
            }
        }

        [Fact]
        public async Task Handler_PageSizeLessThanOne_ClampsToOne()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks(null, 1, 0),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.Single(result.Data!.Items);
            }
        }

        [Fact]
        public async Task Handler_UnknownCategory_ReturnsEmptyPage()
        {
            var (context, connection) = CreateContext(7, 4);
            using (context)
            using (connection)
            {
                var handler = new GetListOfBooksHandler(context);

                var result = await handler.Handle(
                    new GetListOfBooks("unknown", 1, 3),
                    CancellationToken.None);

                Assert.True(result.Successfull);
                Assert.Empty(result.Data!.Items);
            }
        }

        private static (AppDbContext Context, SqliteConnection Connection) CreateContext(
            int bookCount,
            int fantasyCount)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var context = new AppDbContext(options);
            context.Database.EnsureCreated();

            var fantasy = new Category
            {
                Name = "Фантастика",
                NormalizedName = "fantasy"
            };
            var detective = new Category
            {
                Name = "Детектив",
                NormalizedName = "detective"
            };

            context.Categories.AddRange(fantasy, detective);
            context.SaveChanges();

            var books = Enumerable.Range(0, bookCount)
                .Select(index => new Book
                {
                    Name = $"Book {index}",
                    Author = "Author",
                    Description = "Description",
                    Price = 10 + index,
                    CategoryId = index < fantasyCount ? fantasy.Id : detective.Id
                })
                .ToList();

            context.Books.AddRange(books);
            context.SaveChanges();

            return (context, connection);
        }
    }
}
