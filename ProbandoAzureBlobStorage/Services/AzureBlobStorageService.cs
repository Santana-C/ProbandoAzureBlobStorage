using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

namespace ProbandoAzureBlobStorage.Services
{
    public interface IAzureBlobStorageService
    {
        Task<string> UploadImages(Stream file, string name, string contentType);
        Task<string> UploadFiles(Stream file, string name, string contentType);
        Task<List<string>> ListImages(List<string> urlsFromDB, int durationInSeconds);
        Task<List<string>> ListFiles(List<string> urlsFromDB, int durationInSeconds);

    }
    public class AzureBlobStorageService: IAzureBlobStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _connectionString;
        private readonly string _imagesContainer;
        private readonly string _filesContainer;

        public AzureBlobStorageService(IConfiguration configuration)
        {
            this._connectionString = configuration["AzureBlobStorage:ConnectionString"];
            this._imagesContainer = configuration["AzureBlobStorage:ImagesContainer"];
            this._filesContainer = configuration["AzureBlobStorage:FilesContainer"];
            this._blobServiceClient = new BlobServiceClient(_connectionString);
        }
        // Mandamos la imagen, el nombre de la imagen y el formato de imagen con el que se va a guardar
        public async Task<string> UploadImages(Stream file, string name, string contentType)
        {
            // Obtenemos el contenedor de imagenes
            var containerClient = _blobServiceClient.GetBlobContainerClient(_imagesContainer);
            // Si el contenedor no existe le indicamos que lo cree,
            // pero como nuestro recurso no permite publicos le indicamos que no sea de acceso de tipo público
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);
            // Preparamos la subida obteniendo un BlobClient para nuestra imagen
            var blobClient = containerClient.GetBlobClient(name);
            // Subimos la imagen indicando que se trata de cierto formato
            await blobClient.UploadAsync(file, new BlobHttpHeaders { ContentType = contentType });
            // Obtenemos la url y esta la guardamos en la tabla de base de datos
            return blobClient.Uri.ToString();
        }
        public async Task<string> UploadFiles(Stream file, string name, string contentType)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_filesContainer);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);
            var blobClient = containerClient.GetBlobClient(name);
            await blobClient.UploadAsync(file, new BlobHttpHeaders { ContentType = contentType });
            return blobClient.Uri.ToString();
        }

        public async Task<List<string>> ListImages(List<string> urlsFromDB, int durationInSeconds)
        {
            // Obtenemos el contenedor de imágenes
            var containerClient = _blobServiceClient.GetBlobContainerClient(_imagesContainer);
            // Creamos el listado de urls que vamos a devolver
            var urls = new List<string>();
            // Si no indicamos las imagenes que queremos entocnes vamos a devolver todas las imagenes del contenedor
            if (urlsFromDB != null && urlsFromDB.Count > 0)
            {
                // Obtener las urls con acceso solo de las que sí solicitamos
                foreach (var urlFromDB in urlsFromDB)
                {
                    // Obtenemos el nombre de la imagen como está en nuestro contenedor
                    // a partir de la url que guardamos en nuestra BD
                    var blobItemName = urlFromDB.Substring(urlFromDB.LastIndexOf("/") + 1);
                    // Obtenemos el BlobClient para indicar nuestra imagen
                    var blobClient = containerClient.GetBlobClient(blobItemName);
                    // Generamos el la url con permiso y su respectiva duración, pueden ser segundos, minutos, horas, días, etc.
                    urls.Add(GenerateSasUri(blobClient, TimeSpan.FromSeconds(durationInSeconds), "images"));
                }
            }
            else
            {
                await foreach (BlobItem blobItem in containerClient.GetBlobsAsync())
                {
                    var blobClient = containerClient.GetBlobClient(blobItem.Name);
                    urls.Add(GenerateSasUri(blobClient, TimeSpan.FromSeconds(durationInSeconds), "images"));
                }
            }
            return urls;
        }
        public async Task<List<string>> ListFiles(List<string> urlsFromDB, int durationInSeconds)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_filesContainer);
            var urls = new List<string>();
            if (urlsFromDB != null && urlsFromDB.Count > 0)
            {
                foreach (var urlFromDB in urlsFromDB)
                {
                    var blobItemName = urlFromDB.Substring(urlFromDB.LastIndexOf("/") + 1);
                    var blobClient = containerClient.GetBlobClient(blobItemName);
                    urls.Add(GenerateSasUri(blobClient, TimeSpan.FromSeconds(durationInSeconds), "files"));
                }
            }
            else
            {
                await foreach (BlobItem blobItem in containerClient.GetBlobsAsync())
                {
                    var blobClient = containerClient.GetBlobClient(blobItem.Name);
                    urls.Add(GenerateSasUri(blobClient, TimeSpan.FromSeconds(durationInSeconds), "files"));
                }
            }
            return urls;
        }

        // Generamos la url con permiso y este permiso tendrá la duración que indicamos
        private string GenerateSasUri(BlobClient blobClient,TimeSpan duration, string container)
        {
            // Verificamos que la imagen indicada del contenedor pueda generar un permiso de acceso compartido(SAS)
            if (!blobClient.CanGenerateSasUri)
                throw new InvalidOperationException("No se puede generar SAS con la configuracion actual");
            // Creamos el permiso
            var sasBuilder = new BlobSasBuilder
            {
                // En qué contenedor está
                BlobContainerName = blobClient.BlobContainerName,
                // Qué archivo
                BlobName = blobClient.Name,
                // Indica si es un blob(imagen/archivo) o un container, como queremos blob colocamos una b
                Resource = "b",
                // Cuándo expirará el permiso (SAS)
                ExpiresOn = DateTimeOffset.UtcNow.Add(duration)
            };
            // Le indicamos que el permiso será solo para leer
            sasBuilder.SetPermissions(BlobSasPermissions.Read);
            // Obtenemos la ulr con permiso SAS y cierta duración
            return blobClient.GenerateSasUri(sasBuilder).ToString();
        }

    }
}
