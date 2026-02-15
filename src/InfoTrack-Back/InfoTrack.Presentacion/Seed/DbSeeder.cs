using InfoTrack.Dominio.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Security.Cryptography;
using System.Text;

namespace InfoTrack.Presentacion.Seed
{
    public static class DbSeeder
    {
        public static void SeedAdminUser(DBInfotrackContext context, IConfiguration config, IHostEnvironment env)
        {
            // Keep it simple: ensure an initial admin user exists for fresh databases.
            var username = config.GetValue<string>("SeedAdmin:Username") ?? "admin";
            var password = config.GetValue<string>("SeedAdmin:Password");

            if (string.IsNullOrWhiteSpace(password))
            {
                // Avoid silently creating unknown credentials in non-dev environments.
                if (!env.IsDevelopment())
                {
                    return;
                }
                password = "admin";
            }

            var exists = context.Usuarios.AsNoTracking().Any(u => u.Username == username);
            if (exists)
            {
                return;
            }

            context.Usuarios.Add(new UsuarioDTO
            {
                Username = username,
                Contraseña = Sha256Hex(password)
            });
            context.SaveChanges();
        }

        private static string Sha256Hex(string input)
        {
            using var sha256Hash = SHA256.Create();
            var bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
            var builder = new StringBuilder(bytes.Length * 2);
            for (var i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }
}
