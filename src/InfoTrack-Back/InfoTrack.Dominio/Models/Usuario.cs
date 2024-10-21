using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Dominio.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }

        public string User { get; set; }
        public string Password { get; set; }
    }
}
