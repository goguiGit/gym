namespace GymMarket.Application.Exceptions;

public sealed class InvalidImageException(string message, Exception? inner = null) : Exception(message, inner);
