using Dapper;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

public class ProgramacionReporteDA(IConexionFactory factory) : IProgramacionReporteDA
{
    private const string Campos = "IdUsuario, Formato, DiaSemana, Correo, UltimoEnvio";

    public async Task<ProgramacionReporteDto?> ObtenerAsync(int idUsuario)
    {
        using var c = factory.CrearConexion();
        return await c.QuerySingleOrDefaultAsync<ProgramacionReporteDto>($"SELECT {Campos} FROM ReporteProgramado WHERE IdUsuario = @idUsuario", new { idUsuario });
    }

    public async Task GuardarAsync(ProgramacionReporteDto p)
    {
        using var c = factory.CrearConexion();
        await c.ExecuteAsync(
            """
            UPDATE ReporteProgramado SET Formato = @Formato, DiaSemana = @DiaSemana, Correo = @Correo WHERE IdUsuario = @IdUsuario;
            IF @@ROWCOUNT = 0
                INSERT INTO ReporteProgramado (IdUsuario, Formato, DiaSemana, Correo) VALUES (@IdUsuario, @Formato, @DiaSemana, @Correo);
            """, new { p.IdUsuario, p.Formato, p.DiaSemana, p.Correo });
    }

    public async Task EliminarAsync(int idUsuario)
    {
        using var c = factory.CrearConexion();
        await c.ExecuteAsync("DELETE FROM ReporteProgramado WHERE IdUsuario = @idUsuario", new { idUsuario });
    }

    public async Task<List<ProgramacionReporteDto>> PendientesAsync(int diaSemana, DateTime hoy)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<ProgramacionReporteDto>(
            $"SELECT {Campos} FROM ReporteProgramado WHERE DiaSemana = @diaSemana AND (UltimoEnvio IS NULL OR UltimoEnvio < @hoy)",
            new { diaSemana, hoy = hoy.Date })).ToList();
    }

    public async Task MarcarEnviadoAsync(int idUsuario, DateTime hoy)
    {
        using var c = factory.CrearConexion();
        await c.ExecuteAsync("UPDATE ReporteProgramado SET UltimoEnvio = @hoy WHERE IdUsuario = @idUsuario", new { idUsuario, hoy = hoy.Date });
    }
}
