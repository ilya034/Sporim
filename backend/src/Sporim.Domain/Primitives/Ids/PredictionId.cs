using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct PredictionId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static PredictionId New()
    {
        return new PredictionId(Guid.NewGuid());
    }

    public static Result<PredictionId> Create(Guid value, string fieldName = "predictionId")
    {
        return value == Guid.Empty
            ? Result<PredictionId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор прогноза не может быть пустым."))
            : Result<PredictionId>.Success(new PredictionId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
