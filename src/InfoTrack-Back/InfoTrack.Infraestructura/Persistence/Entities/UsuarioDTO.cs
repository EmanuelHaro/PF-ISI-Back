using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Persistence.Entities
{
    public class UsuarioDTO
    {
        [Key]
        public int IdUsuario { get; set; }

        public string Username { get; set; } = string.Empty;
        public string Contraseña { get; set; } = string.Empty;
    }
}
