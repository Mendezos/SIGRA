using SIGRA.Abstracciones.Dtos;

namespace SIGRA.Abstracciones.Flujo;

public interface IAiaAsistenteFlujo
{
    /// <summary>Solo administrador: hace una llamada mínima a Claude para comprobar llave, saldo y modelo.</summary>
    Task<ResultadoPruebaModeloDto> ProbarModeloAsync(int idUsuario);

    /// <summary>
    /// Chatbot (AIA-001 y 011): responde con datos reales usando solo las consultas del catálogo que el rol del usuario puede leer.
    /// Lo que está fuera de alcance se rechaza y lo ambiguo se aclara. Todo queda en el historial del agente y en AiaConsulta.
    /// </summary>
    Task<RespuestaChatAiaDto> ConversarAsync(SolicitudChatAiaDto solicitud, int idUsuario);
}
