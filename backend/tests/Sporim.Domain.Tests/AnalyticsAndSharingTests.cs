using Sporim.Domain.Analytics;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Analytics.ValueObjects;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Sharing;
using Xunit;

namespace Sporim.Domain.Tests;

public sealed class AnalyticsAndSharingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UserStats_RecalculatesWinRateBrierScoreStreaksAndRankChronologically()
    {
        var stats = UserStats.CreateInitial(UserId.New(), Now).Value;
        var rankPolicy = new DefaultRankPolicy();

        // Unordered input samples: chronological order is W, W, L, W, W (5 resolved, 4 wins = 80%, currentStreak=2, maxStreak=2)
        // Brier scores for probabilities:
        // s1: p=0.8, o=1 -> 0.04
        // s2: p=0.7, o=1 -> 0.09
        // s3: p=0.6, o=0 -> 0.36
        // s4: null
        // s5: p=0.9, o=1 -> 0.01
        // Mean Brier = (0.04 + 0.09 + 0.36 + 0.01) / 4 = 0.50 / 4 = 0.1250
        var samples = new[]
        {
            new SettledPredictionSample(PredictionId.New(), true, EstimatedProbability.Create(90).Value,
                Now.AddDays(5)),
            new SettledPredictionSample(PredictionId.New(), false, EstimatedProbability.Create(60).Value,
                Now.AddDays(3)),
            new SettledPredictionSample(PredictionId.New(), true, EstimatedProbability.Create(80).Value,
                Now.AddDays(1)),
            new SettledPredictionSample(PredictionId.New(), true, null, Now.AddDays(4)),
            new SettledPredictionSample(PredictionId.New(), true, EstimatedProbability.Create(70).Value, Now.AddDays(2))
        };

        var result = stats.Recalculate(7, samples, rankPolicy, Now.AddDays(6));

        Assert.True(result.IsSuccess);
        Assert.Equal(7, stats.TotalPredictions);
        Assert.Equal(5, stats.ResolvedPredictions);
        Assert.Equal(4, stats.WinsCount);
        Assert.Equal(80.00m, stats.WinRate.Value);
        Assert.Equal(0.1250m, stats.BrierScore?.Value);
        Assert.Equal(2, stats.Streak.Current);
        Assert.Equal(2, stats.Streak.Max);
        Assert.Equal(PlayerRank.Analyst, stats.Rank);
        Assert.Equal("analyst", stats.Rank.ToCode());
    }

    [Theory]
    [InlineData(4, 4, PlayerRank.Novice)]
    [InlineData(5, 2, PlayerRank.Analyst)]
    [InlineData(15, 8, PlayerRank.Analyst)]
    [InlineData(15, 9, PlayerRank.Strategist)]
    [InlineData(25, 17, PlayerRank.Strategist)]
    [InlineData(25, 18, PlayerRank.Oracle)]
    [InlineData(30, 21, PlayerRank.Oracle)]
    public void DefaultRankPolicy_EvaluatesRankThresholdsCorrectly(int resolved, int wins, PlayerRank expected)
    {
        var computedWinRate = WinRate.FromCounts(wins, resolved).Value;
        var actual = new DefaultRankPolicy().Evaluate(resolved, computedWinRate);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ProofMediaMetadata_TracksRenderLifecycleAndRerenderVersion()
    {
        var shortCode = ShortCode.Create("k9x2mP8q").Value;
        var media = ProofMediaMetadata.CreatePending(PredictionId.New(), shortCode).Value;

        Assert.Equal("/p/k9x2mP8q", media.Link.RelativePath);
        Assert.Equal("https://sporim.ru/p/k9x2mP8q",
            media.Link.ToAbsoluteUri(new Uri("https://sporim.ru")).AbsoluteUri);
        Assert.Equal(MediaRenderStatus.Pending, media.Status);
        Assert.Equal(1, media.RenderVersion);

        var readyResult = media.MarkReady(new Uri("https://cdn.sporim.ru/og/k9x2mP8q-v1.png"), Now);
        Assert.True(readyResult.IsSuccess);
        Assert.Equal(MediaRenderStatus.Ready, media.Status);
        Assert.Equal(Now, media.RenderedAtUtc);

        media.ScheduleRerender();
        Assert.Equal(MediaRenderStatus.Pending, media.Status);
        Assert.Equal(2, media.RenderVersion);

        var failResult = media.MarkFailed("S3 timeout");
        Assert.True(failResult.IsSuccess);
        Assert.Equal(MediaRenderStatus.Failed, media.Status);
        Assert.Equal("S3 timeout", media.FailureReason);
    }

    [Fact]
    public void UserStats_Recalculate_RejectsDuplicatePredictionSamples()
    {
        var stats = UserStats.CreateInitial(UserId.New(), Now).Value;
        var duplicateId = PredictionId.New();
        var samples = new[]
        {
            new SettledPredictionSample(duplicateId, true, EstimatedProbability.Create(80).Value, Now.AddDays(1)),
            new SettledPredictionSample(duplicateId, false, EstimatedProbability.Create(60).Value, Now.AddDays(2))
        };

        var result = stats.Recalculate(2, samples, new DefaultRankPolicy(), Now.AddDays(3));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error?.Code);
    }

    [Fact]
    public void UserStats_RecordPredictionPlaced_AndProofMediaRerender_AreIdempotent()
    {
        Assert.False(default(BrierScore).IsValid);
        var computedBrier = BrierScore.Calculate([(EstimatedProbability.Create(80).Value, true)]);
        Assert.True(computedBrier is { IsValid: true });

        var stats = UserStats.CreateInitial(UserId.New(), Now).Value;
        var predictionId = PredictionId.New();

        Assert.True(stats.RecordPredictionPlaced(new PredictionId(Guid.Empty), Now).IsFailure);
        Assert.True(stats.RecordPredictionPlaced(predictionId, Now).IsSuccess);
        Assert.True(stats.RecordPredictionPlaced(predictionId, Now.AddSeconds(10)).IsSuccess);
        Assert.Equal(1, stats.TotalPredictions);

        var media = ProofMediaMetadata.CreatePending(predictionId, ShortCode.Create("k9x2mP8q").Value).Value;
        // Already pending -> ScheduleRerender does not bump version
        media.ScheduleRerender();
        Assert.Equal(1, media.RenderVersion);

        var imageUrl = new Uri("https://cdn.sporim.ru/og/k9x2mP8q-v1.png");
        Assert.True(media.MarkReady(imageUrl, Now).IsSuccess);
        Assert.True(media.MarkReady(imageUrl, Now.AddMinutes(5)).IsSuccess);
        Assert.Equal(Now, media.RenderedAtUtc);

        // Ready -> ScheduleRerender bumps to v2 once, subsequent calls while Pending stay at v2
        media.ScheduleRerender();
        media.ScheduleRerender();
        Assert.Equal(2, media.RenderVersion);
        Assert.Equal(MediaRenderStatus.Pending, media.Status);
    }
}
