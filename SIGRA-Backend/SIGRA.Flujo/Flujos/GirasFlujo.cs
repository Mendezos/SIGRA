using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.Flujo.Flujos;

public class GirasFlujo(IGirasDA da, INotificacionesDA? avisos = null) : IGirasFlujo
{
    private const int ModuloGiras = 8;

    public Task<string?> CodigoAsync(int idGira) => da.CodigoAsync(idGira);
    public Task<List<OpcionGiraDto>> TecnicosAsync() => da.TecnicosAsync();
    public Task<List<OpcionGiraDto>> VehiculosAsync() => da.VehiculosAsync();
    public Task CrearVehiculoAsync(CrearVehiculoGiraDto vehiculo, int idUsuario)
    {
        vehiculo.Placa = (vehiculo.Placa ?? "").Trim().ToUpperInvariant();
        vehiculo.Descripcion = string.IsNullOrWhiteSpace(vehiculo.Descripcion) ? null : vehiculo.Descripcion.Trim();
        if (vehiculo.Placa.Length is 0 or > 20 || vehiculo.Descripcion?.Length > 100)
            throw new ReglaNegocioException("Ingrese una placa de hasta 20 caracteres y una descripción de hasta 100.");
        return da.CrearVehiculoAsync(vehiculo, idUsuario);
    }
    public Task<List<OpcionGiraDto>> ClientesAsync() => da.ClientesAsync();
    public Task<List<VentaGiraDto>> VentasAsync(int? idGira) => da.VentasAsync(idGira);
    public Task<List<BoletaPendienteGiraDto>> BoletasPendientesAsync(int idUsuario, bool soloAsignadas) =>
        da.BoletasPendientesAsync(idUsuario, soloAsignadas);
    public Task<ConfiguracionGirasDto> ConfiguracionAsync() => da.ConfiguracionAsync();
    public Task GuardarConfiguracionAsync(int minutos, int idUsuario)
    {
        if (minutos is < 1 or > 1440) throw new ReglaNegocioException("La jornada debe estar entre 1 y 1440 minutos.");
        return da.GuardarConfiguracionAsync(minutos, idUsuario);
    }
    public Task GuardarCoordenadasAsync(int idGira, int idGiraCliente, int idUsuario, CoordenadasGiraDto dto)
    {
        if (dto.Latitud is null or < -90 or > 90 || dto.Longitud is null or < -180 or > 180)
            throw new ReglaNegocioException("Ingrese coordenadas válidas.");
        return da.GuardarCoordenadasAsync(idGira, idGiraCliente, idUsuario, dto);
    }
    public Task<List<AuditoriaGiraDto>> AuditoriaAsync(FiltroAuditoriaGirasDto filtro)
    {
        if (filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Desde.Value.Date > filtro.Hasta.Value.Date)
            throw new ReglaNegocioException("La fecha inicial no puede ser posterior a la final.");
        return da.AuditoriaAsync(filtro);
    }
    public Task<List<OpcionGiraDto>> EquiposAsync() => da.EquiposAsync();
    public Task ActualizarEquiposAsync(int idGira, int idGiraCliente, int idUsuario, ActualizarEquiposGiraDto dto)
    {
        if (dto.IdTecnico <= 0 || dto.IdEquipoManual is <= 0)
            throw new ReglaNegocioException("Seleccione un técnico y un equipo válido.");
        return da.ActualizarEquiposAsync(idGira, idGiraCliente, idUsuario, dto);
    }
    public Task<int> CrearExpressAsync(CrearGiraExpressDto dto, int idUsuario)
    {
        dto.Motivo = dto.Motivo?.Trim() ?? "";
        if (dto.IdCliente <= 0 || dto.IdTecnico <= 0 || dto.Motivo.Length is 0 or > 500)
            throw new ReglaNegocioException("Seleccione cliente, técnico e ingrese un motivo de hasta 500 caracteres.");
        return AvisarAsignacionAsync(da.CrearExpressAsync(dto, idUsuario), [dto.IdTecnico]);
    }
    public Task FormalizarExpressAsync(int idGira, FormalizarGiraExpressDto dto, int idUsuario)
    {
        dto.Nombre = dto.Nombre?.Trim() ?? "";
        dto.Objetivo = dto.Objetivo?.Trim() ?? "";
        if (dto.Nombre.Length is 0 or > 150 || dto.Objetivo.Length is 0 or > 1000)
            throw new ReglaNegocioException("Ingrese un nombre y un objetivo válidos.");
        if (dto.Tecnicos is null || dto.Tecnicos.Count == 0 || dto.Tecnicos.Any(id => id <= 0) || dto.Tecnicos.Distinct().Count() != dto.Tecnicos.Count)
            throw new ReglaNegocioException("Seleccione al menos un técnico válido.");
        return ConAvisoAsync(da.FormalizarExpressAsync(idGira, dto, idUsuario), () => AvisarTecnicosAsync(idGira, dto.Tecnicos));
    }
    public Task<List<OpcionGiraDto>> TecnicosGiraAsync(int idGira) => da.TecnicosGiraAsync(idGira);
    public Task<List<ParadaGiraDto>> ParadasAsync(int idGira, int idUsuario, bool soloAsignadas) => da.ParadasAsync(idGira, idUsuario, soloAsignadas);
    public Task QuitarClienteAsync(int idGira, int idGiraCliente, int idUsuario) => da.QuitarClienteAsync(idGira, idGiraCliente, idUsuario);
    public Task<List<ChecklistGiraDto>> ChecklistAsync(int idGira, int idUsuario, bool soloAsignadas) => da.ChecklistAsync(idGira, idUsuario, soloAsignadas);
    public Task OperacionTecnicoAsync(int idGira, int idUsuario, OperacionTecnicoGiraDto dto)
    {
        if (dto.Operacion is not ("Checklist" or "Iniciar" or "Llegada" or "Regreso"))
            throw new ReglaNegocioException("La operación de gira no es válida.");
        return dto.Operacion == "Regreso"
            ? ConAvisoAsync(da.OperacionTecnicoAsync(idGira, idUsuario, dto), () => AvisarRegresoAsync(idGira))
            : da.OperacionTecnicoAsync(idGira, idUsuario, dto);
    }
    public Task CerrarAsync(int idGira, int idUsuario, CerrarGiraDto dto)
    {
        foreach (var texto in new[] { dto.Observaciones, dto.Incidentes, dto.AtencionAdicional })
            if (texto?.Length > 2000) throw new ReglaNegocioException("Las observaciones no pueden superar 2000 caracteres.");
        if (dto.ExcepcionRegreso?.Length > 500) throw new ReglaNegocioException("La excepción no puede superar 500 caracteres.");
        if (dto.MotivoBoletasAbiertas?.Length > 500) throw new ReglaNegocioException("El motivo no puede superar 500 caracteres.");
        if (dto.Ventas is null || dto.Ventas.Any(v => v.IdCliente <= 0 || v.IdEquipo <= 0 || v.Cantidad <= 0 || v.Monto <= 0))
            throw new ReglaNegocioException("Revise el cliente, equipo, cantidad y monto de cada venta.");
        if (dto.SalidaManual.HasValue) dto.SalidaManual = DateTime.SpecifyKind(dto.SalidaManual.Value, DateTimeKind.Unspecified).AddHours(6);
        if (dto.RegresoManual.HasValue) dto.RegresoManual = DateTime.SpecifyKind(dto.RegresoManual.Value, DateTimeKind.Unspecified).AddHours(6);
        return ConAvisoAsync(da.CerrarAsync(idGira, idUsuario, dto), () => AvisarCierreAsync(idGira));
    }
    public Task AgregarClienteAsync(int idGira, AgregarClienteGiraDto dto, int idUsuario)
    {
        if (dto.IdCliente <= 0 || dto.IdTecnico <= 0 || dto.MinutosEstimados < 0)
            throw new ReglaNegocioException("Seleccione un cliente, un técnico y una duración válida.");
        return da.AgregarClienteAsync(idGira, dto, idUsuario);
    }
    public Task OrdenarParadasAsync(int idGira, List<int> paradas, int idUsuario)
    {
        if (paradas is null || paradas.Count == 0) throw new ReglaNegocioException("Debe agregar al menos un cliente antes de definir el orden de visita");
        if (paradas.Any(id => id <= 0) || paradas.Distinct().Count() != paradas.Count)
            throw new ReglaNegocioException("El orden de las paradas no es válido.");
        return da.OrdenarParadasAsync(idGira, paradas, idUsuario);
    }
    public Task<List<GiraListadoDto>> ListarAsync(int idUsuario, bool soloAsignadas, bool historial) => da.ListarAsync(idUsuario, soloAsignadas, historial);

    public Task CancelarAsync(int idGira, int idUsuario, string motivo)
    {
        motivo = motivo?.Trim() ?? "";
        if (motivo.Length is 0 or > 500) throw new ReglaNegocioException("Ingrese un motivo de hasta 500 caracteres.");
        return da.CancelarAsync(idGira, idUsuario, motivo);
    }

    public Task<int> CrearAsync(CrearGiraDto dto, int idCoordinador)
    {
        dto.Nombre = dto.Nombre?.Trim() ?? "";
        dto.Objetivo = dto.Objetivo?.Trim() ?? "";
        if (dto.Nombre.Length is 0 or > 150) throw new ReglaNegocioException("Ingrese un nombre de hasta 150 caracteres.");
        if (dto.Objetivo.Length is 0 or > 1000) throw new ReglaNegocioException("Ingrese un objetivo de hasta 1000 caracteres.");
        if (dto.Tipo is not ("Programada" or "Instalacion")) throw new ReglaNegocioException("Seleccione un tipo de gira válido.");
        if (dto.FechaInicio is null || dto.FechaInicio.Value.Year < 1753) throw new ReglaNegocioException("Seleccione una fecha válida.");
        if (dto.Tecnicos is null || dto.Tecnicos.Count == 0) throw new ReglaNegocioException("Debe asignar al menos un técnico a la gira");
        if (dto.Tecnicos.Any(id => id <= 0) || dto.Tecnicos.Distinct().Count() != dto.Tecnicos.Count)
            throw new ReglaNegocioException("La lista de técnicos no es válida.");
        if (dto.Tipo == "Instalacion")
            ValidarSitioInstalacion(dto.SitioInstalacion);
        else
            dto.SitioInstalacion = null;
        return AvisarAsignacionAsync(da.CrearAsync(dto, idCoordinador), dto.Tecnicos);
    }

    public Task<List<InstalacionPreviaGiraDto>> HistorialInstalacionesAsync(decimal? latitud, decimal? longitud)
    {
        var punto = NormalizarPunto(latitud, longitud);
        return da.HistorialInstalacionesAsync(punto.Latitud, punto.Longitud);
    }

    private static void ValidarSitioInstalacion(SitioInstalacionGiraDto? sitio)
    {
        if (sitio is null) throw new ReglaNegocioException("Indique el sitio de instalación.");
        (sitio.Latitud, sitio.Longitud) = NormalizarPunto(sitio.Latitud, sitio.Longitud);
        sitio.Nombre = sitio.Nombre?.Trim();
        sitio.ReferenciaAnalisis = sitio.ReferenciaAnalisis?.Trim();
        sitio.ReferenciaPermiso = sitio.PropiedadRadifax == true ? null : sitio.ReferenciaPermiso?.Trim();
        if (string.IsNullOrEmpty(sitio.Nombre) || sitio.Nombre.Length > 150 || sitio.PropiedadRadifax is null)
            throw new ReglaNegocioException("Indique el nombre del sitio y si el terreno pertenece a Radifax.");
        if (sitio.ResultadoCobertura is not (null or "Favorable" or "Desfavorable"))
            throw new ReglaNegocioException("El resultado de cobertura no es válido.");
        if (sitio.ResultadoCobertura == "Desfavorable")
            throw new ReglaNegocioException("El punto no tiene cobertura viable. Seleccione otra ubicación.");
        if (sitio.ReferenciaAnalisis?.Length > 300 || sitio.ReferenciaPermiso?.Length > 300)
            throw new ReglaNegocioException("Use hasta 300 caracteres en cada referencia.");
    }

    private static (decimal Latitud, decimal Longitud) NormalizarPunto(decimal? latitud, decimal? longitud)
    {
        if (latitud is null or < -90 or > 90 || longitud is null or < -180 or > 180)
            throw new ReglaNegocioException("Ingrese una latitud y longitud válidas para el sitio.");
        return (decimal.Round(latitud.Value, 6, MidpointRounding.AwayFromZero),
            decimal.Round(longitud.Value, 6, MidpointRounding.AwayFromZero));
    }

    // Avisos de la campana. La operación ya quedó guardada: si el aviso falla, no se revierte.
    private static async Task ConAvisoAsync(Task operacion, Func<Task> aviso)
    {
        await operacion;
        try { await aviso(); } catch { /* el aviso es secundario */ }
    }

    private async Task<int> AvisarAsignacionAsync(Task<int> creacion, IEnumerable<int> tecnicos)
    {
        var idGira = await creacion;
        try { await AvisarTecnicosAsync(idGira, tecnicos); } catch { /* el aviso es secundario */ }
        return idGira;
    }

    // Al técnico asignado: sabe que tiene una gira y cuándo sale.
    private async Task AvisarTecnicosAsync(int idGira, IEnumerable<int> tecnicos)
    {
        if (avisos is null || await da.DatosAvisoAsync(idGira) is not { } gira) return;
        var mensaje = $"Se le asignó la gira {gira.Codigo} «{gira.Nombre}» para el {gira.FechaInicio:dd/MM/yyyy}. Revise las paradas antes de salir.";
        foreach (var idTecnico in tecnicos.Distinct())
            await avisos.RegistrarAsync(idTecnico, ModuloGiras, $"Nueva gira asignada: {gira.Codigo}", mensaje,
                "Gira", idGira, "General", $"GIRA-ASIGNADA:{idGira}:{idTecnico}");
    }

    // Al coordinador, cuando el último técnico marca su regreso: la gira está lista para cerrarse.
    private async Task AvisarRegresoAsync(int idGira)
    {
        if (avisos is null || await da.DatosAvisoAsync(idGira) is not { SinRegreso: 0, IdCoordinador: { } idCoordinador } gira) return;
        await avisos.RegistrarAsync(idCoordinador, ModuloGiras, $"Gira {gira.Codigo}: el equipo regresó",
            $"Todos los técnicos de la gira «{gira.Nombre}» registraron su regreso. La gira está lista para cerrarse.",
            "Gira", idGira, "General", $"GIRA-REGRESO:{idGira}", enviarCorreo: false);
    }

    // A los técnicos, cuando el coordinador cierra la gira.
    private async Task AvisarCierreAsync(int idGira)
    {
        if (avisos is null || await da.DatosAvisoAsync(idGira) is not { } gira) return;
        foreach (var tecnico in await da.TecnicosGiraAsync(idGira))
            await avisos.RegistrarAsync(tecnico.Id, ModuloGiras, $"Gira {gira.Codigo} cerrada",
                $"El coordinador técnico cerró la gira «{gira.Nombre}».", "Gira", idGira, "General",
                $"GIRA-CERRADA:{idGira}:{tecnico.Id}", enviarCorreo: false);
    }
}
