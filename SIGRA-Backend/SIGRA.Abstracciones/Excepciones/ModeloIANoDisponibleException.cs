namespace SIGRA.Abstracciones.Excepciones;

// El modelo de IA no respondió (sin llave, sin saldo, límite de uso, caída o tiempo agotado). El mensaje se puede mostrar al usuario.
public class ModeloIANoDisponibleException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
