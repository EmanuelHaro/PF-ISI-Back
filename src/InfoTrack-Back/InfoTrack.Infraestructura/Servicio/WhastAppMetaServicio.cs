using Azure.Core;
using InfoTrack.Infraestructura.Contrato;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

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

            // 1. Limpiamos el número de cualquier caracter raro
            string limpio = new string(telefono.Where(char.IsDigit).ToArray());

            // 2. Si el número guardado en la DB es 3815616705
            // El curl que funciona pide: 54 + 381 + 15 + 5616705

            string numeroFinal;
            if (limpio.StartsWith("54"))
            {
                numeroFinal = limpio; // Si ya tiene el 54, lo dejamos
            }
            else
            {
                // Formato específico que le funcionó a Meta en tu cuenta:
                // 54 + (Código de área) + 15 + (Número)
                // Como tu DB tiene 3815616705, vamos a insertar el 15 después del 381
                string area = limpio.Substring(0, 3); // 381
                string resto = limpio.Substring(3);  // 5616705
                numeroFinal = "54" + area + "15" + resto;
            }
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine($"[DEBUG] Enviando mensaje a: {numeroFinal}");
            Console.ResetColor();

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroFinal, // Ahora enviará 54381155616705
                type = "text",
                text = new { body = mensaje }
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
