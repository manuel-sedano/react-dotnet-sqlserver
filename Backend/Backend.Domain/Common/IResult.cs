namespace Backend.Domain.Common;

public interface IResult
{
    bool IsFailure { get; }
    bool IsSuccess { get; }
}
