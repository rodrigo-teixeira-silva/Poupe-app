namespace PoupeApp.Application.Common.Exceptions;

// Dados de entrada inválidos. A camada Web converte em HTTP 400.
public class ValidationException(string message, Exception? innerException = null) : Exception(message, innerException);
