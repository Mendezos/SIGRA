-- AIA-008: reglas del agente con su configuración vigente. Sin @Codigo devuelve todas.
CREATE PROCEDURE [dbo].[sp_AiaRegla_Listar]
    @Codigo VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdRegla, r.Codigo, r.IdHistoria, r.Nombre, r.Descripcion, r.Condicion, r.Accion, r.ResponsableEscalamiento,
           r.ParametrosJson, r.Activa, r.Version, r.FechaModificacion, r.IdUsuarioModifico, u.Nombre AS UsuarioModifico
    FROM AiaRegla r
    LEFT JOIN Usuario u ON u.IdUsuario = r.IdUsuarioModifico
    WHERE @Codigo IS NULL OR r.Codigo = @Codigo
    ORDER BY r.IdHistoria, r.Codigo;
END;
