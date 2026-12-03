-- AIA-008: versiones anteriores de una regla, de la más reciente a la más antigua, con quién hizo cada cambio.
CREATE PROCEDURE [dbo].[sp_AiaRegla_Historial]
    @Codigo VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.IdVersion, v.Version, v.Condicion, v.Accion, v.ResponsableEscalamiento, v.ParametrosJson, v.Activa,
           v.Observacion, v.Fecha, v.IdUsuario, u.Nombre AS Usuario
    FROM AiaReglaVersion v
    INNER JOIN AiaRegla r ON r.IdRegla = v.IdRegla
    LEFT JOIN Usuario u ON u.IdUsuario = v.IdUsuario
    WHERE r.Codigo = @Codigo
    ORDER BY v.Version DESC;
END;
