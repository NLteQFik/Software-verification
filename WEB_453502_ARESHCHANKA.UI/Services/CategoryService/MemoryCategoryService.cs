namespace WEB_453502_ARESHCHANKA.UI.Services.CategoryService
{
    public class MemoryCategoryService : ICategoryService
    {
        public Task<ResponseData<List<Category>>> GetCategoryListAsync()
        {
            var categories = new List<Category>
            {
                new Category 
                { 
                    Id = 1, 
                    Name = "Фантастика",         
                    NormalizedName = "fantasy" 
                },
                new Category 
                { 
                    Id = 2, 
                    Name = "Детектив",           
                    NormalizedName = "detective" 
                },
                new Category 
                { 
                    Id = 3, 
                    Name = "Роман",             
                    NormalizedName = "romance" 
                },
                new Category 
                { 
                    Id = 4, 
                    Name = "Научная литература", 
                    NormalizedName = "science" 
                },
                new Category 
                { 
                    Id = 5, 
                    Name = "Приключения",        
                    NormalizedName = "adventure" 
                },
                new Category 
                { 
                    Id = 6, 
                    Name = "Ужасы",              
                    NormalizedName = "horror" 
                },
                new Category 
                { 
                    Id = 7, 
                    Name = "Классика",           
                    NormalizedName = "classic" 
                }
            };

            var result = ResponseData<List<Category>>.Success(categories);
            return Task.FromResult(result);
        }
    }
}
