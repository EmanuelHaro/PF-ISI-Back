using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;

namespace InfoTrack.Aplicacion.Servicio;

public class TramiteServicio : ITramiteServicio
{
    private readonly ITramiteRepository _tramiteRepository;

    public TramiteServicio(ITramiteRepository tramiteRepository)
    {
        _tramiteRepository = tramiteRepository;
    }

    public Task<List<Tramite>> ListarTramites() => _tramiteRepository.ListarAsync();
}

