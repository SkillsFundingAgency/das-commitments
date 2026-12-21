using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Domain;
using SFA.DAS.CommitmentsV2.Mapping.CocApprovals;
using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.Services;

public class PriceChangeDecider(PriceScheduleMapper priceScheduleMapper)
{
    public const string FuturePriceReason = "The price change includes a date in the future.";
    public const string NonPositivePriceReason = "The price change has a trainingPrice of zero or less.";
    public const string MaximumPriceReason = "The total cost must be £100,000 or less";
    public const string StartDateRejectedReason = "The price change was rejected because the start date change was rejected.";

    public PriceChangeDecision Decide(IReadOnlyList<PriceRecord> prices, IEnumerable<PriceHistory> priceHistory, DateTime utcToday)
    {
        if (prices == null || prices.Count == 0)
        {
            return null;
        }

        var history = priceHistory ?? [];
        var oldJson = priceScheduleMapper.Map(history);
        var newJson = priceScheduleMapper.Map(prices);

        if (prices.Any(price => price.TrainingPrice <= 0))
        {
            return new PriceChangeDecision
            {
                Status = CocApprovalItemStatus.AutoRejected,
                Reason = NonPositivePriceReason,
                Old = oldJson,
                New = newJson,
                StoreNewRow = true,
                PendingPriceAction = PendingPriceAction.MarkSuperseded
            };
        }

        if (prices.Any(price => price.EffectiveFrom?.Date > utcToday.Date))
        {
            return new PriceChangeDecision
            {
                Status = CocApprovalItemStatus.AutoRejected,
                Reason = FuturePriceReason,
                Old = oldJson,
                New = newJson,
                StoreNewRow = true,
                PendingPriceAction = PendingPriceAction.MarkSuperseded
            };
        }

        var latestPrice = prices
            .Where(price => price?.EffectiveFrom != null && price.TrainingPrice != null && price.AssessmentPrice != null)
            .OrderByDescending(price => price.EffectiveFrom)
            .FirstOrDefault();

        if (latestPrice != null
            && latestPrice.TrainingPrice.Value + latestPrice.AssessmentPrice.Value > Constants.MaximumApprenticeshipCost)
        {
            return new PriceChangeDecision
            {
                Status = CocApprovalItemStatus.AutoRejected,
                Reason = MaximumPriceReason,
                Old = oldJson,
                New = newJson,
                StoreNewRow = true,
                PendingPriceAction = PendingPriceAction.MarkSuperseded
            };
        }

        if (priceScheduleMapper.LatestEpisodesMatch(history, prices))
        {
            return new PriceChangeDecision
            {
                Status = CocApprovalItemStatus.Reversal,
                Old = oldJson,
                New = newJson,
                StoreNewRow = false,
                PendingPriceAction = PendingPriceAction.MarkReversal
            };
        }

        if (latestPrice != null && IsTotalNotIncreased(history, latestPrice))
        {
            return new PriceChangeDecision
            {
                Status = CocApprovalItemStatus.AutoApproved,
                Old = oldJson,
                New = newJson,
                StoreNewRow = true,
                PendingPriceAction = PendingPriceAction.MarkSuperseded
            };
        }

        return new PriceChangeDecision
        {
            Status = CocApprovalItemStatus.Pending,
            Old = oldJson,
            New = newJson,
            StoreNewRow = true,
            PendingPriceAction = PendingPriceAction.MarkSuperseded
        };
    }

    private static bool IsTotalNotIncreased(IEnumerable<PriceHistory> history, PriceRecord latestPrice)
    {
        var currentLatestEpisode = history.OrderBy(episode => episode.FromDate).LastOrDefault();

        return currentLatestEpisode != null
            && latestPrice.TrainingPrice.Value + latestPrice.AssessmentPrice.Value <= currentLatestEpisode.Cost;
    }
}

public class PriceChangeDecision
{
    public CocApprovalItemStatus Status { get; init; }
    public string Reason { get; init; }
    public string Old { get; init; }
    public string New { get; init; }
    public bool StoreNewRow { get; init; }
    public PendingPriceAction PendingPriceAction { get; init; }
}

public enum PendingPriceAction
{
    MarkReversal,
    MarkSuperseded
}
