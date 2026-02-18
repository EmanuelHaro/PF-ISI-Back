using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Contrato
{
    public interface IWhatsAppServicio
    {
        Task<bool> EnviarAvisoTurnoEnVentanillaAsync(string telefono, string codigoTurno);
        Task<bool> EnviarMensajeLibreAsync(string telefono, string mensaje);
    }
}
