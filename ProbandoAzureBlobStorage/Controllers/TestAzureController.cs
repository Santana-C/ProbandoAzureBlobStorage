using Microsoft.AspNetCore.Mvc;
using ProbandoAzureBlobStorage.Middleware;
using ProbandoAzureBlobStorage.Services;
using System;

namespace ProbandoAzureBlobStorage.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class TestAzureController : ControllerBase
    {
        private readonly IAzureBlobStorageService blobService;

        public TestAzureController(IAzureBlobStorageService blobService)
        {
            this.blobService = blobService;
        }

        //Para subir solo imágenes
        [HttpPost("upload-image")]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("file empty");
            // Se comprime y optimizan las imágenes
            var webStream = await ImageProcessingMiddleware.ConvertImageToWebp(file, 80);
            var name = Guid.NewGuid().ToString() + ".webp";
            var url = await blobService.UploadImages(webStream, name, "image/webp");
            return Ok(new { url });
        }
        //Para subir solo archivos como PDF
        [HttpPost("upload-file")]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("file empty");
            using var fileStream = file.OpenReadStream();
            var extension = Path.GetExtension(file.FileName);
            var name = Guid.NewGuid().ToString() + extension;
            var url = await blobService.UploadFiles(fileStream, name, file.ContentType);
            return Ok(new { url });
        }
        // Aquí no indicamos ninguna imagen, por lo que traerá todas las imágenes del contenedor de imágenes
        [HttpGet("list-images")]
        public async Task<IActionResult> ListImages()
        {
            var urls = await blobService.ListImages(null, 30);
            return Ok(urls);
        }
        // Aquí no indicamos ninguna archivo, por lo que traerá todas los archivos del contenedor de archivos
        [HttpGet("list-files")]
        public async Task<IActionResult> ListFiles()
        {
            var urls = await blobService.ListFiles(null, 30);
            return Ok(urls);
        }


        // Record de ayuda para indicar qué es lo que esperamos en el Form de la petición
        public record BlobRequest(List<string> urls);

        // Aquí indicamos las imagenes que queremos ver (ya con permiso)
        [HttpGet("view-images")]
        public async Task<IActionResult> ViewImages([FromBody] BlobRequest request)
        {
            var result = new List<string>();
            result = await blobService.ListImages(request.urls, 120);
            return Ok(result);
        }
        // Aquí indicamos los archivos que queremos ver (ya con permiso)
        [HttpGet("view-files")]
        public async Task<IActionResult> ViewFiles([FromBody] BlobRequest request)
        {
            var result = new List<string>();
            result = await blobService.ListFiles(request.urls, 120);
            return Ok(result);
        }
    }
}
