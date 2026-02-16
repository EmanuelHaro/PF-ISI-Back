using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Utilities;

namespace InfoTrack.Aplicacion.Servicio;

public class FilaServicio : IFilaServicio
{
    private readonly IFilaRepository _filaRepository;
    private readonly ITurnoRepository _turnoRepository;
    private readonly ITramiteRepository _tramiteRepository;
    private readonly IWhatsAppServicio _whatsAppServicio;

    public FilaServicio(
        IFilaRepository filaRepository,
        ITurnoRepository turnoRepository,
        ITramiteRepository tramiteRepository,
        IWhatsAppServicio whatsAppServicio)
    {
        _filaRepository = filaRepository;
        _turnoRepository = turnoRepository;
        _tramiteRepository = tramiteRepository;
        _whatsAppServicio = whatsAppServicio;
    }

    public async Task<Turno> AgregarTurnoAFila(double? legajo, int tipoDeTramite)
    {
        var turnoConLegajoEnFila = await _filaRepository.ObtenerFilaPorLegajoAsync(legajo);
        if (turnoConLegajoEnFila != null)
        {
            throw new TaskCanceledException("El legajo ya se encuentra en la fila, no se puede sacar 2 turnos");
        }

        var tramite = await _tramiteRepository.ObtenerPorIdAsync(tipoDeTramite);
        if (tramite == null)
        {
            throw new TaskCanceledException("No se encontro el tramite");
        }

        var nuevoTurno = new Turno
        {
            NombreTurno = await GenerarNumeroTurnoAsync(),
            Legajo = legajo,
            IdTramite = tramite.IdTramite,
            IdEstadoTurno = (int)IdEstadoTurno.Pendiente,
            FechaDeCreacion = SystemClock.UtcNow,
            FechaUltimaModificacion = SystemClock.UtcNow,
        };

        var turnoCreado = await _turnoRepository.CrearAsync(nuevoTurno);
        await _filaRepository.CrearAsync(turnoCreado.IdTurno);

        return turnoCreado;
    }

    public Task<List<FilaVirtual>> ObtenerFila() => _filaRepository.ObtenerFilaAsync();

    public Task<bool> EliminarTurnoDeFila(int IdfilaVirtual) => _filaRepository.EliminarAsync(IdfilaVirtual);

    public async Task<Turno> AtenderTurno(int idTurno)
    {
        var filaEnAtencion = await _filaRepository.ObtenerFilaEnAtencionAsync();
        if (filaEnAtencion != null)
        {
            throw new TaskCanceledException("Ya hay una fila en atencion");
        }

        var actualizado = await _turnoRepository.ActualizarEstadoAsync(
            idTurno,
            (int)IdEstadoTurno.Atendiendo,
            SystemClock.UtcNow);

        if (!actualizado)
        {
            throw new TaskCanceledException("No se pudo editar");
        }

        var turno = await _turnoRepository.ObtenerPorIdAsync(idTurno);
        if (turno == null)
        {
            throw new TaskCanceledException("No se encontro al turno");
        }

        if (!string.IsNullOrWhiteSpace(turno.Telefono))
        {
            var mensaje = "¡Hola! Tu turno está siendo atendido. Por favor, acércate a la ventanilla correspondiente.";
            _ = _whatsAppServicio.EnviarNotificacionAsync(turno.Telefono, mensaje);
        }

        return turno;
    }
    // En InfoTrack.Aplicacion.Servicio/FilaServicio.cs

    public async Task<Turno?> ObtenerTurnoEnVentanilla()
    {
        // 1. Usamos el repositorio de fila que ya sabe buscar el que está en atención
        var filaEnAtencion = await _filaRepository.ObtenerFilaEnAtencionAsync();

        if (filaEnAtencion == null)
        {
            return null;
        }

        // 2. Buscamos los datos completos del turno asociado a esa fila
        return await _turnoRepository.ObtenerPorIdAsync(filaEnAtencion.IdTurno);
    }

    public async Task<Turno> CancelarTurno(int idTurno)
    {
        var fila = await _filaRepository.ObtenerPorTurnoIdAsync(idTurno);
        if (fila == null)
        {
            throw new TaskCanceledException("No se encontro la fila");
        }

        var eliminado = await _filaRepository.EliminarAsync(fila.IdFilaVirtual);
        if (!eliminado)
        {
            throw new TaskCanceledException("No se pudo eliminar la fila");
        }

        var actualizado = await _turnoRepository.ActualizarEstadoAsync(
            idTurno,
            (int)IdEstadoTurno.Cancelado,
            SystemClock.UtcNow);

        if (!actualizado)
        {
            throw new TaskCanceledException("No se pudo editar");
        }

        return await _turnoRepository.ObtenerPorIdAsync(idTurno) ?? throw new TaskCanceledException("No se encontro al turno");
    }

    public async Task<Turno> FinalizarAtencion()
    {
        var filaEnAtencion = await _filaRepository.ObtenerFilaEnAtencionAsync();
        if (filaEnAtencion == null)
        {
            throw new TaskCanceledException("No se encontro fila en atencion");
        }

        var eliminado = await _filaRepository.EliminarAsync(filaEnAtencion.IdFilaVirtual);
        if (!eliminado)
        {
            throw new TaskCanceledException("No se pudo eliminar la fila");
        }

        var actualizado = await _turnoRepository.ActualizarEstadoAsync(
            filaEnAtencion.IdTurno,
            (int)IdEstadoTurno.Atendido,
            SystemClock.UtcNow);

        if (!actualizado)
        {
            throw new TaskCanceledException("No se pudo editar");
        }

        return await _turnoRepository.ObtenerPorIdAsync(filaEnAtencion.IdTurno) ?? throw new TaskCanceledException("No se encontro al turno");
    }

    public Task<int> CantidadPersonasAdelanteAsync(int idTurno) => _turnoRepository.CantidadPersonasAdelanteAsync(idTurno);

    public Task<int> ObtenerEstadoTurno(int idTurno) => _turnoRepository.ObtenerEstadoTurnoAsync(idTurno);

    public Task<bool> ActualizarTelefonoTurno(int idTurno, string? telefono)
    {
        var normalized = PhoneNormalizer.NormalizeForWhatsapp(telefono);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Task.FromResult(false);
        }
        return _turnoRepository.ActualizarTelefonoAsync(idTurno, normalized);
    }

    private async Task<string> GenerarNumeroTurnoAsync()
    {
        var ultimoTurno = await _turnoRepository.ObtenerUltimoTurnoDeHoyUtcAsync();
        if (ultimoTurno == null || string.IsNullOrWhiteSpace(ultimoTurno.NombreTurno))
        {
            return "A01";
        }

        var numero = ultimoTurno.NombreTurno.Substring(1);
        var letra = ultimoTurno.NombreTurno.Substring(0, 1);
        if (numero == "99")
        {
            return $"{(char)(letra[0] + 1)}01";
        }

        return $"{letra}{(int.Parse(numero) + 1).ToString("D2")}";
    }
}
