using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Utilities;
using Microsoft.Extensions.Configuration;

namespace InfoTrack.Aplicacion.Servicio;

public class FilaServicio : IFilaServicio
{
    private const string DefaultTurnosTimeZoneId = "America/Argentina/Buenos_Aires";
    private readonly IFilaRepository _filaRepository;
    private readonly ITurnoRepository _turnoRepository;
    private readonly ITramiteRepository _tramiteRepository;
    private readonly IWhatsAppServicio _whatsAppServicio;
    private readonly TimeZoneInfo _turnosTimeZone;

    public FilaServicio(
        IFilaRepository filaRepository,
        ITurnoRepository turnoRepository,
        ITramiteRepository tramiteRepository,
        IWhatsAppServicio whatsAppServicio,
        IConfiguration configuration)
    {
        _filaRepository = filaRepository;
        _turnoRepository = turnoRepository;
        _tramiteRepository = tramiteRepository;
        _whatsAppServicio = whatsAppServicio;
        _turnosTimeZone = ResolveTurnosTimeZone(configuration["Turnos:TimeZoneId"]);
    }

    public async Task<Turno> AgregarTurnoAFila(double? legajo, int tipoDeTramite, string? deviceId, string? nombreAlumno = null, string? carreraAlumno = null, string? comisionAlumno = null)
    {
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            var turnoEnFilaPorDispositivo = await _filaRepository.ObtenerFilaPorDeviceIdAsync(deviceId);
            if (turnoEnFilaPorDispositivo != null)
            {
                throw new TaskCanceledException("Este dispositivo ya tiene un turno activo en la fila.");
            }
        }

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
            DeviceId = deviceId,
            IdTramite = tramite.IdTramite,
            IdEstadoTurno = (int)IdEstadoTurno.Pendiente,
            FechaDeCreacion = SystemClock.UtcNow,
            FechaUltimaModificacion = SystemClock.UtcNow,

            // 👇 Pegamos los datos del SIU al turno antes de guardarlo
            NombreCompletoAlumno = nombreAlumno,
            CarreraAlumno = carreraAlumno,
            ComisionAlumno = comisionAlumno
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
            var codigoTurno = turno.NombreTurno;
            _ = _whatsAppServicio.EnviarAvisoTurnoEnVentanillaAsync(turno.Telefono, codigoTurno);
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

    public async Task<Turno> CancelarTurno(int idTurno, string? motivoCancelacion)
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
            SystemClock.UtcNow,
            motivoCancelacion);

        if (!actualizado)
        {
            throw new TaskCanceledException("No se pudo editar");
        }

        return await _turnoRepository.ObtenerPorIdAsync(idTurno) ?? throw new TaskCanceledException("No se encontro al turno");
    }

    public async Task<Turno> CancelarTurnoPorPublicToken(string publicToken, string? motivoCancelacion = null)
    {
        var turno = await _turnoRepository.ObtenerPorPublicTokenAsync(publicToken);
        if (turno == null)
        {
            throw new TaskCanceledException("No se encontro al turno");
        }

        return await CancelarTurno(turno.IdTurno,motivoCancelacion);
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

    public Task<int> CantidadPersonasAdelantePorPublicTokenAsync(string publicToken) =>
        _turnoRepository.CantidadPersonasAdelantePorPublicTokenAsync(publicToken);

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

    public async Task<bool> ActualizarTelefonoTurnoPorPublicToken(string publicToken, string? telefono)
    {
        var turno = await _turnoRepository.ObtenerPorPublicTokenAsync(publicToken);
        if (turno == null) return false;
        return await ActualizarTelefonoTurno(turno.IdTurno, telefono);
    }

    public async Task<bool> LegajoDisponibleAsync(double legajo)
    {
        var turnoConLegajoEnFila = await _filaRepository.ObtenerFilaPorLegajoAsync(legajo);
        return turnoConLegajoEnFila == null;
    }

    private async Task<string> GenerarNumeroTurnoAsync()
    {
        var ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(SystemClock.UtcNow, _turnosTimeZone);
        var inicioDiaLocal = new DateTime(ahoraLocal.Year, ahoraLocal.Month, ahoraLocal.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var finDiaLocalExclusivo = inicioDiaLocal.AddDays(1);
        var inicioDiaUtc = TimeZoneInfo.ConvertTimeToUtc(inicioDiaLocal, _turnosTimeZone);
        var finDiaUtcExclusivo = TimeZoneInfo.ConvertTimeToUtc(finDiaLocalExclusivo, _turnosTimeZone);

        var ultimoTurno = await _turnoRepository.ObtenerUltimoTurnoEnRangoUtcAsync(inicioDiaUtc, finDiaUtcExclusivo);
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

    private static TimeZoneInfo ResolveTurnosTimeZone(string? configuredTimeZoneId)
    {
        var timeZoneId = string.IsNullOrWhiteSpace(configuredTimeZoneId)
            ? DefaultTurnosTimeZoneId
            : configuredTimeZoneId;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(DefaultTurnosTimeZoneId);
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(DefaultTurnosTimeZoneId);
        }
    }
}
