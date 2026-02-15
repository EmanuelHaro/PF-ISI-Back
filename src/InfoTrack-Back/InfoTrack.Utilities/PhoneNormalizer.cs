using System;
using System.Linq;

namespace InfoTrack.Utilities
{
    public static class PhoneNormalizer
    {
        // Normalize phone numbers into digits-only E.164-like format (no leading '+').
        // For Argentina-centric UX, accept:
        // - E.164 with +54... or 54...
        // - Local 10-digit (area+number): 3816790844 => 5493816790844 (mobile default)
        public static string NormalizeForWhatsapp(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var digits = new string(input.Where(char.IsDigit).ToArray());
            if (digits.Length == 0)
            {
                return string.Empty;
            }

            // If already includes country code, keep it.
            if (digits.StartsWith("54"))
            {
                return digits;
            }

            // If user provides local AR number (area+subscriber), assume AR mobile and prefix 549.
            // Example: 3816790844 => 5493816790844
            if (digits.Length == 10)
            {
                return "549" + digits;
            }

            // Fallback: return digits as-is (caller may reject/validate separately).
            return digits;
        }
    }
}

