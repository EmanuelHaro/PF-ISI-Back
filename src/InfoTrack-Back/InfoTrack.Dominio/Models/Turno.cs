using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Dominio.Models
{
    public class Turno
    {
        public int IdTurno { get; set; }


        public string NombreTurno { get; set; } = string.Empty;
        public string? PublicToken { get; set; }
        public string? DeviceId { get; set; }
        public double? Legajo { get; set; }
        public DateTime FechaDeCreacion { get; set; }
        public DateTime FechaUltimaModificacion { get; set; }
        public DateTime? FechaInicioAtencion { get; set; }
        public string? NombreCompletoAlumno { get; set; }
        public string? CarreraAlumno { get; set; }
        public string? ComisionAlumno { get; set; }

        public int IdEstadoTurno { get; set; }
        public virtual EstadoTurno? EstadoTurno { get; set; }

        public int IdTramite { get; set; }
        public virtual Tramite? Tramite { get; set; }

        public string? Telefono { get; set; }

        public string? MotivoCancelacion { get; set; }

        //public int IdUsuario { get; set; }
        //public virtual UsuarioDTO? Usuario { get; set; }
    }
}
