using MediatR;
using WEB_453502_ARESHCHANKA.API.Services;

namespace WEB_453502_ARESHCHANKA.API.UseCases
{
    public sealed record SaveImage(IFormFile File) : IRequest<string>;

    public class SaveImageHandler(
        IWebHostEnvironment env,
        IHttpContextAccessor httpContextAccessor)
        : IRequestHandler<SaveImage, string>
    {
        public async Task<string> Handle(SaveImage request, CancellationToken cancellationToken)
        {
            if (!ImageFileValidator.IsValid(request.File))
            {
                throw new InvalidDataException("Only image files are allowed");
            }

            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var imagesPath = Path.Combine(webRoot, "Images");
            Directory.CreateDirectory(imagesPath);

            var extension = Path.GetExtension(request.File.FileName);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(imagesPath, fileName);

            await using (var stream = File.Create(filePath))
            {
                await request.File.CopyToAsync(stream, cancellationToken);
            }

            var httpContext = httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException("HttpContext is not available");

            return $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/Images/{fileName}";
        }
    }
}
