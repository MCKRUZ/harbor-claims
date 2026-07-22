namespace HarborClaims.Api.Claims;

// What intake did with a report. Every value is an acceptance — none is a rejection.
public enum IntakeResult
{
    // A new claim was opened for a loss not already on file.
    Opened,

    // The report joined a claim already on file (D-07).
    Merged,

    // Intake would not guess: no match key, or more than one claim in the window.
    RoutedToManualReview,
}
