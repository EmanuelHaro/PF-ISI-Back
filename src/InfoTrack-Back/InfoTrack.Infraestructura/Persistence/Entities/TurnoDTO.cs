using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Persistence.Entities
{
    public class TurnoDTO
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdTurno { get; set; }

        public string NombreTurno { get; set; } = string.Empty;
        [MaxLength(64)]
        public string? PublicToken { get; set; }
        [MaxLength(64)]
        public string? DeviceId { get; set; }
        public double Legajo { get; set; }
        public DateTime FechaDeCreacion { get; set; }
        public DateTime FechaUltimaModificacion { get; set; }
        public DateTime? FechaInicioAtencion { get; set; }

        public string? NombreCompletoAlumno { get; set; }
        public string? CarreraAlumno { get; set; }
        public string? ComisionAlumno { get; set; }

        public int IdEstadoTurno { get; set; }
        [ForeignKey("IdEstadoTurno")]
        public virtual EstadoTurnoDTO? EstadoTurno{ get; set; }

        public int IdTramite { get; set; }
        [ForeignKey("IdTramite")]
        public virtual TramiteDTO? Tramite { get; set; }

        //public int IdUsuario { get; set; }
        //[ForeignKey("IdUsuario")]
        //public virtual UsuarioDTO? Usuario { get; set; }

        [MaxLength(32)]
        public string? Telefono { get; set; }

        public string? MotivoCancelacion { get; set; }


    }
}
