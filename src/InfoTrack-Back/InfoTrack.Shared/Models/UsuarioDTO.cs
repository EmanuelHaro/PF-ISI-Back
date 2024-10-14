using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared.Models
{
    public class UsuarioDTO
    {
        [Key]
        public int IdUsuario { get; set; }

        public string User { get; set; }
        public string Password { get; set; }
    }
}
