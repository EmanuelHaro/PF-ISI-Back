using InfoTrack.Aplicacion.Contrato;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using InfoTrack.Utilities;

namespace InfoTrack.Infraestructura.Servicio
{
    public class WhatsAppMetaServicio : IWhatsAppServicio
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public WhatsAppMetaServicio(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<bool> EnviarAvisoTurnoEnVentanillaAsync(string telefono, string codigoTurno)
        {
            var numeroFinal = ObtenerNumeroNormalizado(telefono);
            if (numeroFinal == null) return false;
            var templateName = _configuration["WhatsAppMeta:TemplateName"] ?? "aviso_turno_ventanilla";
            var languageCode = _configuration["WhatsAppMeta:LanguageCode"] ?? "es_AR";

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroFinal,
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = languageCode },
                    components = new[]
                    {
                        new
                        {
                            type = "body",
                            parameters = new[]
                            {
                                new { type = "text", text = codigoTurno }
                            }
                        }
                    }
                }
            };

            return await EnviarPayloadAsync(payload, numeroFinal);
        }

        public async Task<bool> EnviarMensajeLibreAsync(string telefono, string mensaje)
        {
            var numeroFinal = ObtenerNumeroNormalizado(telefono);
            if (numeroFinal == null) return false;

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroFinal,
                type = "text",
                text = new
                {
                    body = mensaje
                }
            };

            return await EnviarPayloadAsync(payload, numeroFinal);
        }

        private string? ObtenerNumeroNormalizado(string telefono)
        {
            var numeroFinal = PhoneNormalizer.NormalizeForWhatsapp(telefono);
            if (string.IsNullOrWhiteSpace(numeroFinal))
            {
                return null;
            }

            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine($"[DEBUG] Enviando mensaje a: {numeroFinal}");
            Console.ResetColor();
            return numeroFinal;
        }

        private async Task<bool> EnviarPayloadAsync(object payload, string numeroFinal)
        {
            var phoneId = _configuration["WhatsAppMeta:PhoneId"];
            var token = _configuration["WhatsAppMeta:AccessToken"];
            var url = $"{_configuration["WhatsAppMeta:ApiUrl"]}{phoneId}/messages";

            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Mensaje enviado a: {numeroFinal} con exito!!");
                Console.ResetColor();
                return true;
            }

            var errorBody = await response.Content.ReadAsStringAsync();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n---------- [META API ERROR] ----------");
            Console.WriteLine($"Status: {response.StatusCode}");
            Console.WriteLine($"Detalle: {errorBody}");
            Console.WriteLine("--------------------------------------\n");
            Console.ResetColor();
            return false;
        }
    }
}
