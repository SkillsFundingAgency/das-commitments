using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Domain;

namespace SFA.DAS.CommitmentsV2.Services.ValidationService;

public partial class ValidationService
{
    public IEnumerable<Error> ValidateRecognisePriorLearning(BulkUploadAddDraftApprenticeshipRequest csvRecord)
    {
        if (csvRecord.StartDate < Constants.RecognisePriorLearningBecomesRequiredOn)
        {
            if (csvRecord.RecognisePriorLearning != null)
            {
                yield return new Error("RecognisePriorLearning", "<b>RPL data</b> should not be entered when the start date is before 1 August 2022.");
            }

            yield break;
        }

        if (csvRecord.RecognisePriorLearning == null && csvRecord.RecognisePriorLearningAsString != null)
        {
            yield return new Error("RecognisePriorLearning",
                "Enter whether <b>prior learning</b> is recognised as 'true' or 'false'.");
        }

        if (csvRecord.RecognisePriorLearning == null &&
            csvRecord.StartDate >= Constants.RecognisePriorLearningBecomesRequiredOn)
        {
            yield return new Error("RecognisePriorLearning", "Enter whether <b>prior learning</b> is recognised.");
        }
    }

    private static bool IsRplRequired(BulkUploadAddDraftApprenticeshipRequest csvRecord)
    {
        return csvRecord.StartDate >= Constants.RecognisePriorLearningBecomesRequiredOn
               && csvRecord.RecognisePriorLearning == true;
    }
}