using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Persistence.Entities
{
    public class FilaVirtualDTO
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdFilaVirtual { get; set; }

        public int IdTurno { get; set; }
        [ForeignKey("IdTurno")]
        public virtual TurnoDTO? Turno { get; set; }
    }
}
