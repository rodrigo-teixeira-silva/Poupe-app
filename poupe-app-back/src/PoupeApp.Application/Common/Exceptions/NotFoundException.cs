namespace PoupeApp.Application.Common.Exceptions;

// Recurso não encontrado. A camada Web converte em HTTP 404.
public class NotFoundException(string message, Exception? innerException = null) : Exception(message, innerException);
