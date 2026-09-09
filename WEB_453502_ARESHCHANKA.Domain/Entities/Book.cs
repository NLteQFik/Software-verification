using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WEB_453502_ARESHCHANKA.Domain.Entities
{
    public class Book
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        // Путь к файлу изображения обложки (например, "Images/book1.jpg")
        public string? Image { get; set; }
        // MIME-тип изображения (например, "image/jpeg")
        public string? MimeType { get; set; }
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
