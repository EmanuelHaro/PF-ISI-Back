using InfoTrack.Shared.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared
{
    public class Notificacion
    {
        public int IdNotificacion { get; set; }

        public string Mensaje { get; set; }
        public DateTime FechaEnvio { get; set; }

        public int IdUsuario { get; set; }
        public virtual UsuarioDTO? Usuario { get; set; }
    }
}
