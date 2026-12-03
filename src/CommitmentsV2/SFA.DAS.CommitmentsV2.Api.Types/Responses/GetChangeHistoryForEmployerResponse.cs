using System;
using System.Collections.Generic;

namespace SFA.DAS.CommitmentsV2.Api.Types.Responses;

public class GetChangeHistoryForEmployerResponse
{
    public List<ChangeHistory> ChangeHistory { get; set; }
    public int TotalNumberOfRecords { get; set; }
    public int TotalChangeHistory { get; set; }
    public int PageNumber { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public ChangeHistoryFiltersValue ChangeHistoryFiltersValue { get; set; }
}

public class ChangeHistoryFiltersValue
{
    public List<ChangeHistoryProvider> Providers { get; set; } = [];
}

public class ChangeHistoryProvider
{
    public long Ukprn { get; set; }
    public string Name { get; set; }
}