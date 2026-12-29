namespace PostsManagement.Application.Common;

public sealed class ConcurrencyConflictException(Exception inner)
    : Exception("The post was modified or deleted by another request.", inner);
