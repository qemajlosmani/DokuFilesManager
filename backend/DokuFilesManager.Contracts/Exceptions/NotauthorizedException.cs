namespace DokuFilesManager.Contracts.Exceptions;

/// <summary>The user is signed in but may not do this (HTTP 403).</summary>
public class NotauthorizedException(string message) : Exception(message);
