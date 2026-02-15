using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;

namespace InfoTrack.Services.Servicio;

public class EstadoTurnoServicio : IEstadoTurnoServicio
{
    private readonly IEstadoTurnoRepository _estadoTurnoRepository;

    public EstadoTurnoServicio(IEstadoTurnoRepository estadoTurnoRepository)
    {
        _estadoTurnoRepository = estadoTurnoRepository;
    }

    public Task<List<EstadoTurno>> ListarEstadoTurnos() => _estadoTurnoRepository.ListarAsync();

    public async Task<EstadoTurno> ObtenerEstadoTurno(int idEstadoTurno)
    {
        var estado = await _estadoTurnoRepository.ObtenerPorIdAsync(idEstadoTurno);
        return estado ?? throw new TaskCanceledException("No se encontraron resultados");
    }
}

