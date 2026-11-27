namespace WEB_453502_ARESHCHANKA.UI.Services.FileService
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file);
    }
}
