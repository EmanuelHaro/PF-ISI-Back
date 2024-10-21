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


        public string NombreTurno { get; set; }
        public double Legajo { get; set; }
        public DateTime FechaTurno { get; set; }
        public DateTime HoraDePedido { get; set; }
        public DateTime HoraRealAtencion { get; set; }


        public int IdEstadoTurno { get; set; }
        public virtual EstadoTurnoDTO? EstadoTurno { get; set; }

        public int IdTramite { get; set; }
        public virtual TramiteDTO? Tramite { get; set; }

        //public int IdUsuario { get; set; }
        //public virtual UsuarioDTO? Usuario { get; set; }
    }
}
