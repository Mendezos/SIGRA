-- Detalle de una cuenta con sus datos personales. El listado (sp_Cuenta_Listar) no los devuelve.
CREATE PROCEDURE dbo.sp_Cuenta_Obtener
    @IdUsuario INT = NULL,
    @Correo VARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        v.IdUsuario, v.Nombre, v.Correo, v.Cedula, v.FechaNacimiento, v.Telefono, v.Direccion,
        v.EstadoCivil, v.GradoAcademico, v.Salario, v.IdRol, v.Rol, v.Activo, v.Bloqueada,
        u.IntentosFallidos, u.BloqueadoHasta, v.FechaCreacion, v.UltimoAcceso,
        (SELECT TOP 1 CASE WHEN o.Nombre COLLATE Latin1_General_100_CI_AI = u.Nombre THEN N'Mismo nombre que ' ELSE N'Mismo teléfono que ' END + o.Correo
         FROM dbo.Usuario o
         WHERE o.IdUsuario <> u.IdUsuario AND o.IdCliente IS NULL
           AND (o.Nombre COLLATE Latin1_General_100_CI_AI = u.Nombre
                OR NULLIF(REPLACE(REPLACE(REPLACE(o.Telefono, '-', ''), ' ', ''), '+506', ''), '') = REPLACE(REPLACE(REPLACE(u.Telefono, '-', ''), ' ', ''), '+506', ''))
         ORDER BY o.IdUsuario) AS PosibleDuplicado
    FROM dbo.vw_CuentaDetalle v
    INNER JOIN dbo.Usuario u ON u.IdUsuario = v.IdUsuario
    WHERE v.IdUsuario = @IdUsuario OR (@IdUsuario IS NULL AND v.Correo = @Correo);
END;
