using Microsoft.AspNetCore.WebUtilities;

namespace Ofertownia.Offers.Api.Http;

/// <summary>
/// Replaces the English default titles of problem details created by the framework
/// (unknown route, malformed body, unhandled exception) with Polish ones.
/// </summary>
public static class PolishProblemTitles
{
    private static readonly Dictionary<int, string> Titles = new()
    {
        [StatusCodes.Status400BadRequest] = "Nieprawidłowe żądanie",
        [StatusCodes.Status404NotFound] = "Nie znaleziono",
        [StatusCodes.Status405MethodNotAllowed] = "Niedozwolona metoda",
        [StatusCodes.Status415UnsupportedMediaType] = "Nieobsługiwany format danych",
        [StatusCodes.Status500InternalServerError] = "Wystąpił nieoczekiwany błąd",
    };

    public static void Apply(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var status = problem.Status ?? StatusCodes.Status500InternalServerError;
        var hasDefaultTitle = context.Exception is not null || problem.Title == ReasonPhrases.GetReasonPhrase(status);

        if (hasDefaultTitle && Titles.TryGetValue(status, out var title))
        {
            problem.Title = title;
        }
    }
}
