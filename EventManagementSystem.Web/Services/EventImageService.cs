
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace EventManagementSystem.Web.Services
{
    public class EventImageService
    {
        private const long MaxFileSize = 5 * 1024 * 1024;

        private readonly string _uploadDirectory;

        public EventImageService(IWebHostEnvironment environment)
        {
            var webRoot = environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(
                    environment.ContentRootPath,
                    "wwwroot"
                );
            }

            _uploadDirectory = Path.Combine(
                webRoot,
                "uploads",
                "events"
            );

            Directory.CreateDirectory(_uploadDirectory);
        }

        public async Task<string> SaveAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                throw new InvalidDataException("Please select an image.");

            if (file.Length > MaxFileSize)
                throw new InvalidDataException(
                    "Image size cannot exceed 5 MB."
                );

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".webp")
            {
                throw new InvalidDataException(
                    "Only JPG, PNG and WEBP images are allowed."
                );
            }

            var header = new byte[12];

            await using (var input = file.OpenReadStream())
            {
                await input.ReadExactlyAsync(
                    header.AsMemory(),
                    cancellationToken
                );
            }

            var validImage = extension switch
            {
                ".jpg" or ".jpeg" =>
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                ".png" =>
                    header[0] == 0x89 &&
                    header[1] == 0x50 &&
                    header[2] == 0x4E &&
                    header[3] == 0x47 &&
                    header[4] == 0x0D &&
                    header[5] == 0x0A &&
                    header[6] == 0x1A &&
                    header[7] == 0x0A,

                ".webp" =>
                    header[0] == 0x52 &&
                    header[1] == 0x49 &&
                    header[2] == 0x46 &&
                    header[3] == 0x46 &&
                    header[8] == 0x57 &&
                    header[9] == 0x45 &&
                    header[10] == 0x42 &&
                    header[11] == 0x50,

                _ => false
            };

            if (!validImage)
                throw new InvalidDataException(
                    "The selected file is not a valid supported image."
                );

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(_uploadDirectory, fileName);

            await using (var output = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await file.CopyToAsync(
                    output,
                    cancellationToken
                );
            }

            return $"/uploads/events/{fileName}";
        }

        public Task DeleteAsync(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !imagePath.StartsWith(
                    "/uploads/events/",
                    StringComparison.Ordinal))
            {
                return Task.CompletedTask;
            }

            var fileName = Path.GetFileName(imagePath);

            if (string.IsNullOrWhiteSpace(fileName))
                return Task.CompletedTask;

            var fullPath = Path.Combine(
                _uploadDirectory,
                fileName
            );

            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Task.CompletedTask;
        }
    }
}
