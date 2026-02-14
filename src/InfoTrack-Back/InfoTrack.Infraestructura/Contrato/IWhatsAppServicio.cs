using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Contrato
{
    public interface IWhatsAppServicio
    {
        Task<bool> EnviarNotificacionAsync(string telefono, string mensaje);
    }
}
