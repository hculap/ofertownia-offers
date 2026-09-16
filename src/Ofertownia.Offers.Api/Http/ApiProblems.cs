namespace Ofertownia.Offers.Api.Http;

public static class ApiProblems
{
    public static IResult MissingDemoUser(string detail) =>
        TypedResults.Problem(title: "Brak użytkownika demo", detail: detail, statusCode: StatusCodes.Status401Unauthorized);

    public static IResult Validation(ValidationErrors errors) =>
        TypedResults.ValidationProblem(errors.ToDictionary(), title: "Nieprawidłowe dane");

    public static IResult NotFound(string detail) =>
        TypedResults.Problem(title: "Nie znaleziono", detail: detail, statusCode: StatusCodes.Status404NotFound);

    public static IResult Conflict(string detail) =>
        TypedResults.Problem(title: "Konflikt", detail: detail, statusCode: StatusCodes.Status409Conflict);
}
