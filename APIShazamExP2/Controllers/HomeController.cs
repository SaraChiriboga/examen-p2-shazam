using APIShazamExP2.Models;
using System.Web.Mvc; // Usamos System.Web.Mvc para el .NET Framework
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Net.Http.Headers;

namespace APIShazamExP2.Controllers
{
    // Hereda de System.Web.Mvc.Controller
    public class HomeController : Controller
    {
        // 🚨 Configuración de la Shazam Core API (RAPIDAPI)
        private readonly string RapidApiKey = "8dc5227429msh4796947b83210aep1f2e9fjsn0e057337184e";
        private readonly string RapidApiHost = "shazam-core.p.rapidapi.com";
        private readonly string BaseUrl = "https://shazam-core.p.rapidapi.com/v1/search/multi";

        private readonly HttpClient _httpClient;

        public HomeController()
        {
            _httpClient = new HttpClient();
        }

        // El tipo de retorno es ActionResult
        public ActionResult Index()
        {
            return View();
        }

        // Método BuscarCancion (POST) - Consumo de API
        [HttpPost]
        public async Task<ActionResult> BuscarCancion(string terminoBusqueda)
        {
            if (string.IsNullOrWhiteSpace(terminoBusqueda))
            {
                return View("Index");
            }

            ResultadoCancion resultado = null;

            string query = Uri.EscapeDataString(terminoBusqueda);
            // Construye la URL de búsqueda por canción
            string fullUrl = $"{BaseUrl}?query={query}&search_type=SONGS&offset=0";

            try
            {
                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Get,
                    RequestUri = new Uri(fullUrl),
                    Headers =
                    {
                        { "x-rapidapi-key", RapidApiKey },
                        { "x-rapidapi-host", RapidApiHost },
                    },
                };

                using (var response = await _httpClient.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();

                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    // Log para diagnóstico: imprime el JSON completo en Output (temporal)
                    Debug.WriteLine("Shazam API response:");
                    Debug.WriteLine(jsonResponse);

                    // Parseamos como JObject para búsqueda flexible de nodos
                    JObject root = null;
                    try
                    {
                        root = JObject.Parse(jsonResponse);
                    }
                    catch (JsonException je)
                    {
                        ViewBag.Error = "Respuesta JSON inválida de la API.";
                        Debug.WriteLine($"JSON parse error: {je.Message}");
                        ViewBag.JsonResponse = jsonResponse;
                        return View("Index", resultado);
                    }

                    // Busca cualquier objeto que tenga título/nombre y artista (varias variantes de claves)
                    var candidate = root
                        .Descendants()
                        .OfType<JObject>()
                        .FirstOrDefault(o =>
                            (o["title"] != null || o["name"] != null || (o["attributes"]?["name"] != null)) &&
                            (o["subtitle"] != null || o["artistName"] != null || o["artist"] != null || (o["attributes"]?["artistName"] != null))
                        );

                    if (candidate != null)
                    {
                        string title = (string)(candidate["title"] ?? candidate["name"] ?? candidate["attributes"]?["name"]);
                        string artist = (string)(candidate["subtitle"] ?? candidate["artistName"] ?? candidate["artist"] ?? candidate["attributes"]?["artistName"]);

                        // obtiene un id si existe (no confundir con Spotify id)
                        string songId = (string)(candidate["id"] ?? candidate["key"] ?? candidate["attributes"]?["shazam_id"]);

                        string spotifyId = null;
                        if (!string.IsNullOrEmpty(songId))
                        {
                            // Nota: esto NO garantiza que sea un id de Spotify. Es solo para demo de embed si se desea.
                            spotifyId = songId;
                        }

                        resultado = new ResultadoCancion
                        {
                            Titulo = title,
                            Artista = artist,
                            EnlaceSpotifyEmbed = spotifyId != null ? $"https://open.spotify.com/embed/track/{spotifyId}" : null
                        };
                    }
                    else
                    {
                        // No se encontraron nodos que parezcan canciones: exponemos el JSON para inspección
                        ViewBag.Error = "No se encontraron resultados para la búsqueda.";
                        ViewBag.JsonResponse = jsonResponse; // útil para depurar en la vista (temporal)
                        Debug.WriteLine("No se encontró un nodo candidato en el JSON de respuesta.");
                    }
                }
            }
            catch (HttpRequestException e)
            {
                ViewBag.Error = $"Error de conexión con la API. Verifique la clave y el host.";
                Debug.WriteLine($"Error de solicitud: {e.Message}");
            }
            catch (Exception e)
            {
                ViewBag.Error = $"Ocurrió un error interno o de deserialización. Detalles: {e.Message}";
                Debug.WriteLine($"Error general: {e.Message}");
            }

            return View("Index", resultado);
        }
    }
}