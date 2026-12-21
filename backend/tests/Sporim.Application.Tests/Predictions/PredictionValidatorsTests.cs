using Sporim.Application.Features.Predictions.Commands.CreatePrediction;
using Sporim.Application.Features.Predictions.Queries.GetMyPredictions;
using Sporim.Domain.Primitives.Ids;
using Xunit;

namespace Sporim.Application.Tests.Predictions;

public sealed class PredictionValidatorsTests
{
    private readonly CreatePredictionCommandValidator _createValidator = new();
    private readonly GetMyPredictionsQueryValidator _myPredictionsValidator = new();

    [Fact]
    public void CreatePredictionValidator_AcceptsValidCommand()
    {
        var command = new CreatePredictionCommand(
            EventId: EventId.New(),
            OutcomeId: OutcomeId.New(),
            Stake: 100,
            Thesis: "Команда в отличной форме.",
            EstimatedProbability: 70,
            ExpectedCoefficient: 1.8m,
            IdempotencyKeyRaw: Guid.NewGuid().ToString());

        var result = _createValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void CreatePredictionValidator_RejectsInvalidIdempotencyKey(string? rawKey)
    {
        var command = new CreatePredictionCommand(
            EventId: EventId.New(),
            OutcomeId: OutcomeId.New(),
            Stake: 100,
            IdempotencyKeyRaw: rawKey);

        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "IdempotencyKeyRaw");
    }

    [Fact]
    public void CreatePredictionValidator_RejectsNegativeStakeAndOutOfRangeProbability()
    {
        var command = new CreatePredictionCommand(
            EventId: EventId.New(),
            OutcomeId: OutcomeId.New(),
            Stake: -10,
            Thesis: new string('a', 501),
            EstimatedProbability: 100,
            ExpectedCoefficient: 0m,
            IdempotencyKeyRaw: Guid.NewGuid().ToString());

        var result = _createValidator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Stake");
        Assert.Contains(result.Errors, e => e.PropertyName == "Thesis");
        Assert.Contains(result.Errors, e => e.PropertyName == "EstimatedProbability");
        Assert.Contains(result.Errors, e => e.PropertyName == "ExpectedCoefficient");
    }

    [Fact]
    public void GetMyPredictionsValidator_AcceptsValidAndEmptyFilters()
    {
        Assert.True(_myPredictionsValidator.Validate(new GetMyPredictionsQuery()).IsValid);
        Assert.True(_myPredictionsValidator.Validate(new GetMyPredictionsQuery("open", "esports")).IsValid);
        Assert.True(_myPredictionsValidator.Validate(new GetMyPredictionsQuery("awaiting_result", "pop_culture")).IsValid);
    }

    [Fact]
    public void GetMyPredictionsValidator_RejectsUnknownStatusOrCategory()
    {
        var badStatus = _myPredictionsValidator.Validate(new GetMyPredictionsQuery(Status: "unknown"));
        var badCategory = _myPredictionsValidator.Validate(new GetMyPredictionsQuery(Category: "unknown"));

        Assert.False(badStatus.IsValid);
        Assert.False(badCategory.IsValid);
    }
}
