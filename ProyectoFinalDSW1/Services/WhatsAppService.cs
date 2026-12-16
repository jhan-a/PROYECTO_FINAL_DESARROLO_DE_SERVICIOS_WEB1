using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ProyectoFinalDSW1.Services
{
    // Configuración de la API de WhatsApp Cloud (Meta). Sección "WhatsApp" de appsettings.
    // Si Token o PhoneNumberId están vacíos NO se envía nada por la API y el sistema solo usa los
    // enlaces wa.me (botones "WhatsApp"), que no necesitan ninguna configuración.
    public class WhatsAppOptions
    {
        public string Token { get; set; } = string.Empty;          // token de acceso de la app de Meta
        public string PhoneNumberId { get; set; } = string.Empty;  // id del número emisor (NO es el número en sí)
        public string ApiVersion { get; set; } = "v21.0";
    }

    // Avisa por WhatsApp al cliente cuando el taller le escribe en el chat general.
    // Un fallo solo se registra en el log y nunca rompe el envío del mensaje.
    public class WhatsAppService
    {
        private readonly HttpClient _http;
        private readonly WhatsAppOptions _opciones;
        private readonly ILogger<WhatsAppService> _log;

        public WhatsAppService(HttpClient http, IOptions<WhatsAppOptions> opciones, ILogger<WhatsAppService> log)
        {
            _http = http;
            _opciones = opciones.Value;
            _log = log;
            _http.Timeout = TimeSpan.FromSeconds(10);
        }

        public bool Configurado =>
            !string.IsNullOrWhiteSpace(_opciones.Token) && !string.IsNullOrWhiteSpace(_opciones.PhoneNumberId);

        // Los teléfonos del sistema son celulares de Perú de 9 dígitos (917834039); WhatsApp necesita el código de país
        public static string Internacional(string telefono) => "51" + telefono;

        // Enlace que abre WhatsApp (app o web) con ese número y un texto ya escrito
        public static string Enlace(string telefono, string? texto = null)
        {
            var url = $"https://wa.me/{Internacional(telefono)}";
            return string.IsNullOrWhiteSpace(texto) ? url : url + "?text=" + Uri.EscapeDataString(texto);
        }

        // Nota de Meta: un texto libre solo se entrega si esa persona escribió al número de la empresa en las
        // últimas 24 h; fuera de esa ventana hace falta una plantilla aprobada.
        public async Task EnviarTextoAsync(string telefono, string texto)
        {
            if (!Configurado || string.IsNullOrWhiteSpace(telefono)) return;

            try
            {
                var url = $"https://graph.facebook.com/{_opciones.ApiVersion}/{_opciones.PhoneNumberId}/messages";
                var cuerpo = JsonSerializer.Serialize(new
                {
                    messaging_product = "whatsapp",
                    to = Internacional(telefono),
                    type = "text",
                    text = new { body = texto }
                });

                using var peticion = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(cuerpo, Encoding.UTF8, "application/json")
                };
                peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opciones.Token);

                using var respuesta = await _http.SendAsync(peticion);
                if (!respuesta.IsSuccessStatusCode)
                {
                    var detalle = await respuesta.Content.ReadAsStringAsync();
                    _log.LogWarning("WhatsApp respondió {Codigo}: {Detalle}", (int)respuesta.StatusCode, detalle);
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "No se pudo enviar el aviso por WhatsApp");
            }
        }
    }
}
