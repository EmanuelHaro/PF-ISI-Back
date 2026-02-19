using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Services.Contrato;

namespace InfoTrack.Services.Servicio;

public class TurnoServicio : ITurnoServicio
{
    private readonly ITurnoRepository _turnoRepository;

    public TurnoServicio(ITurnoRepository turnoRepository)
    {
        _turnoRepository = turnoRepository;
    }

    public Task<Turno> AgregarTurno(Turno turno) => _turnoRepository.CrearAsync(turno);

    public async Task<Turno> ObtenerTurnoById(int idTurno)
    {
        var turno = await _turnoRepository.ObtenerPorIdAsync(idTurno);
        return turno ?? throw new TaskCanceledException("No se encontraron resultados");
    }

    public async Task<Turno> ObtenerTurnoByPublicToken(string publicToken)
    {
        var turno = await _turnoRepository.ObtenerPorPublicTokenAsync(publicToken);
        return turno ?? throw new TaskCanceledException("No se encontraron resultados");
    }

    public async Task<IEnumerable<Turno>> ObtenerTurnos()
    {
        var turnos = await _turnoRepository.ObtenerTodosAsync();
        return turnos ?? new List<Turno>();
    }

    public Task<List<Turno>> ObtenerTurnosPendientesAsync() => _turnoRepository.ObtenerPendientesAsync();

    public Task<int> CantidadPersonasAdelanteAsync(int idTurno) => _turnoRepository.CantidadPersonasAdelanteAsync(idTurno);

    public Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken) =>
        _turnoRepository.CantidadPersonasAdelantePorPublicTokenAsync(publicToken);

    public async Task<Turno> ObtenerProximoTurnoAsync()
    {
        var turno = await _turnoRepository.ObtenerProximoPendienteAsync();
        return turno ?? throw new TaskCanceledException("No se encontraron resultados");
    }
}
