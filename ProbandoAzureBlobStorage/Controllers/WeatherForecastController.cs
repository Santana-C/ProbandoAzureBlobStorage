using Microsoft.AspNetCore.Mvc;
using ProbandoAzureBlobStorage.Middleware;
using ProbandoAzureBlobStorage.Services;

namespace ProbandoAzureBlobStorage.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly AzureBlobStorageService blobService;

        public WeatherForecastController( AzureBlobStorageService blobService)
        {
            this.blobService = blobService;
        }

        [HttpPost("subir-imagen")]
        public async Task<IActionResult> SubirImagen(IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest("Archivo vacío");
            var webpStream = await ImageProcessingMiddleware.ConvertirAWebpAsync(archivo, 80);

            var nombre = Guid.NewGuid().ToString() + ".webp";

            var url = await blobService.SubirImagenAsync1(webpStream, nombre, "image/webp");

            return Ok(new { url });
        }

        [HttpGet("listar-imagenes")]
        public async Task<IActionResult> ListarImagenes()
        {
            var urls = await blobService.ListarImagenesAsync();
            return Ok(urls);
        }

    }
}
