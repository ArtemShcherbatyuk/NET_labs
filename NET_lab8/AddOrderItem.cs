namespace Shop.BLL.Common;

// Тип винятку визначає код відповіді
public class NotFoundException : Exception
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} з id {key}: запис не знайдено")
    {
    }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}

// Знадобиться в ПР №8
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
