using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Dominio.Models
{
    public class Notificacion
    {
        public int IdNotificacion { get; set; }

        public string Mensaje { get; set; } = string.Empty;
        public DateTime FechaEnvio { get; set; }

        public int IdTurno { get; set; }
        public virtual TurnoDTO? Turno { get; set; }
    }
}
