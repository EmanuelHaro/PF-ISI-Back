using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared.Models
{
    public class Turno
    {
        [Key]
        public int IdTurno { get; set; }

        public int IdEstadoTurno { get; set; }
        [ForeignKey("IdEstadoTurno")]
        public virtual EstadoTurno? EstadoTurno{ get; set; }

        public int IdTramite { get; set; }
        [ForeignKey("IdTramite")]
        public virtual Tramite? Tramite { get; set; }


    }
}
