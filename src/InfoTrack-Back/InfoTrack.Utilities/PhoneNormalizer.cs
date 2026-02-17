using System;
using System.Linq;

namespace InfoTrack.Utilities
{
    public static class PhoneNormalizer
    {
        public static string NormalizeForWhatsapp(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var digits = new string(input.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return string.Empty;

            // Si el número ya viene con el 54 y tiene el 15 (formato Meta Sandbox)
            // Ejemplo: 5438115... (14 dígitos)
            if (digits.StartsWith("54") && digits.Length == 14)
            {
                return digits;
            }

            // Si viene el número de 10 dígitos (3815616705)
            // Lo transformamos al formato que Meta te aceptó en el curl: 54 + area + 15 + resto
            if (digits.Length == 10)
            {
                string area = digits.Substring(0, 3); // 381
                string resto = digits.Substring(3);   // 5616705
                return "54" + area + "15" + resto;    // 54381155616705
            }

            // Si viene con el 549 (formato internacional que guarda tu DB actual)
            // Lo "limpiamos" para quitarle el 9 y ponerle el 15
            if (digits.StartsWith("549") && digits.Length == 13)
            {
                string area = digits.Substring(3, 3);
                string resto = digits.Substring(6);
                return "54" + area + "15" + resto;
            }

            return digits;
        }
    }
}

