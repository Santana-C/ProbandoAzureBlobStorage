using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace ProbandoAzureBlobStorage.Middleware
{
    public static class ImageProcessingMiddleware
    {
        public static async Task<Stream> ConvertImageToWebp(IFormFile file, int quality = 75, int maxWidth = 1920)
        {
            using var inputStream = file.OpenReadStream();
            var outputStream = new MemoryStream();
            using var image = await Image.LoadAsync(inputStream);
            if(image.Width > maxWidth)
            {
                int newHeight = (int)(image.Height * ((float)maxWidth / image.Width));
                image.Mutate(image => image.Resize(maxWidth, newHeight));
            }

            var encoder = new WebpEncoder { Quality = quality };
            await image.SaveAsync(outputStream, encoder);

            outputStream.Position = 0;
            return outputStream;
        }
    }
}
