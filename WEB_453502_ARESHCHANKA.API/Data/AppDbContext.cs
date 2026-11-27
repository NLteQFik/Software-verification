using Microsoft.EntityFrameworkCore;
using WEB_453502_ARESHCHANKA.Domain.Entities;

namespace WEB_453502_ARESHCHANKA.API.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Book> Books => Set<Book>();
        public DbSet<Category> Categories => Set<Category>();
    }
}
