namespace WEB_453502_ARESHCHANKA.API.Services
{
    public static class ImageFileValidator
    {
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".gif",
            ".webp"
        };

        public static bool IsValid(IFormFile file)
        {
            return file.Length > 0
                && AllowedExtensions.Contains(Path.GetExtension(file.FileName));
        }

        public static string GetMimeType(IFormFile file)
        {
            if (!string.IsNullOrWhiteSpace(file.ContentType))
            {
                return file.ContentType;
            }

            return Path.GetExtension(file.FileName).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };
        }
    }
}
