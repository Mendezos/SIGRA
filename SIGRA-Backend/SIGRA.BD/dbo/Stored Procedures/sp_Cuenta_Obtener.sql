-- Detalle de una cuenta con sus datos personales. El listado (sp_Cuenta_Listar) no los devuelve.
CREATE PROCEDURE dbo.sp_Cuenta_Obtener
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        v.IdUsuario, v.Nombre, v.Correo, v.Cedula, v.FechaNacimiento, v.Telefono, v.Direccion,
        v.EstadoCivil, v.GradoAcademico, v.Salario, v.IdRol, v.Rol, v.Activo, v.Bloqueada,
        u.IntentosFallidos, u.BloqueadoHasta, v.FechaCreacion, v.UltimoAcceso
    FROM dbo.vw_CuentaDetalle v
    INNER JOIN dbo.Usuario u ON u.IdUsuario = v.IdUsuario
    WHERE v.IdUsuario = @IdUsuario;
END;
