namespace QuizMaster.API.Utilities.Exceptions
{
    public sealed class ConflictException(string message, Exception innerException) 
        : Exception(message, innerException);
    
}
