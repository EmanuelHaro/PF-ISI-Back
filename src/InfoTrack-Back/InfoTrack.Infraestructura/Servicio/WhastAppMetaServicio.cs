using Azure.Core;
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

        public async Task<bool> EnviarNotificacionAsync(string telefono, string mensaje)
        {
            var phoneId = _configuration["WhatsAppMeta:PhoneId"];
            var token = _configuration["WhatsAppMeta:AccessToken"];
            var url = $"{_configuration["WhatsAppMeta:ApiUrl"]}{phoneId}/messages";

            // Standardize to digits-only (no '+') so it matches how recipients are registered in Meta.
            var numeroFinal = PhoneNormalizer.NormalizeForWhatsapp(telefono);
            if (string.IsNullOrWhiteSpace(numeroFinal))
            {
                return false;
            }
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine($"[DEBUG] Enviando mensaje a: {numeroFinal}");
            Console.ResetColor();

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroFinal,
                type = "template",
                template = new
                {
                    name = "aviso_turno_ventanilla", // El nombre exacto que le pusiste en Meta
                    language = new { code = "es_AR" },
                    components = new[]
                    {
                        new
                        {
                            type = "body",
                            parameters = new[]
                            {
                                new { type = "text", text = mensaje } // Aquí inyectás el {{1}}
                            }
                        }
                    }
                }
            };

            // ... código de envío ...

            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Mensaje enviado a: {numeroFinal} con exito!!");
            Console.ResetColor();

            if (!response.IsSuccessStatusCode)
            {
                // Leemos el error que devuelve Meta (viene en JSON)
                var errorBody = await response.Content.ReadAsStringAsync();

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n---------- [META API ERROR] ----------");
                Console.WriteLine($"Status: {response.StatusCode}");
                Console.WriteLine($"Detalle: {errorBody}");
                Console.WriteLine("--------------------------------------\n");
                Console.ResetColor();
            }

            return response.IsSuccessStatusCode;
        }

    }
}
