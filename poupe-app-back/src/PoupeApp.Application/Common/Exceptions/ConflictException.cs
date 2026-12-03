namespace PoupeApp.Application.Common.Exceptions;

// Violação de regra de negócio/unicidade. A camada Web converte em HTTP 409.
public class ConflictException(string message, Exception? innerException = null) : Exception(message, innerException);
