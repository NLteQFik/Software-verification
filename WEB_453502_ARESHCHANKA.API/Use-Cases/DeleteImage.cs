using MediatR;

namespace WEB_453502_ARESHCHANKA.API.UseCases
{
    public sealed record DeleteImage(string? ImageUrl) : IRequest;

    public class DeleteImageHandler(IWebHostEnvironment env) : IRequestHandler<DeleteImage>
    {
        public Task Handle(DeleteImage request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.ImageUrl))
            {
                return Task.CompletedTask;
            }

            var imagePath = Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out var uri)
                ? uri.AbsolutePath
                : request.ImageUrl;

            if (!imagePath.StartsWith("/Images/", StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            var fileName = Path.GetFileName(imagePath);
            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var filePath = Path.Combine(webRoot, "Images", fileName);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            return Task.CompletedTask;
        }
    }
}
