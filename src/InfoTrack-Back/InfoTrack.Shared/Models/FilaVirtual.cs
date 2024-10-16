using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared.Models
{
    public class FilaVirtual
    {
        public int IdFilaVirtual { get; set; }

        public int IdTurno { get; set; }
        public virtual Turno? Turno { get; set; }
    }
}
