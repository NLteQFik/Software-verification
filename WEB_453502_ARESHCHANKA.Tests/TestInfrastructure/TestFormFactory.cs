using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

/// <summary>
/// Фабрика тестовых файлов и multipart-форм.
/// </summary>
public static class TestFormFactory
{
    public static FormFile CreateFile(
        string fileName = "cover.jpg",
        string contentType = "image/jpeg",
        byte[]? content = null)
    {
        content ??= new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };
        var stream = new MemoryStream(content);
        var file = new FormFile(stream, 0, stream.Length, "file", fileName)
        {
            Headers = new HeaderDictionary
            {
                ["Content-Type"] = contentType
            }
        };

        return file;
    }

    public static MultipartFormDataContent CreateBookForm(
        object book,
        FormFile? file = null,
        string json = "")
    {
        var form = new MultipartFormDataContent();
        var payload = string.IsNullOrEmpty(json)
            ? JsonSerializer.Serialize(book)
            : json;

        form.Add(new StringContent(payload, Encoding.UTF8), "book");

        if (file is not null)
        {
            using var source = file.OpenReadStream();
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);

            var fileContent = new ByteArrayContent(buffer.ToArray());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                file.ContentType ?? "application/octet-stream");
            form.Add(fileContent, "file", file.FileName);
        }

        return form;
    }
}
