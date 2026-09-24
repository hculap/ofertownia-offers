using System.Diagnostics.CodeAnalysis;
using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers;

public static class OfferValidator
{
    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 5000;
    public const int CityMaxLength = 60;

    public static bool TryValidate(
        OfferRequest request,
        [NotNullWhen(true)] out OfferContent? content,
        out ValidationErrors errors)
    {
        errors = new ValidationErrors();
        var title = request.Title?.Trim();
        var description = request.Description?.Trim();
        var city = request.City?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            errors.Add("title", "Tytuł jest wymagany.");
        }
        else if (title.Length is < TitleMinLength or > TitleMaxLength)
        {
            errors.Add("title", $"Tytuł musi mieć od {TitleMinLength} do {TitleMaxLength} znaków.");
        }

        if (string.IsNullOrEmpty(description))
        {
            errors.Add("description", "Opis jest wymagany.");
        }
        else if (description.Length > DescriptionMaxLength)
        {
            errors.Add("description", $"Opis może mieć najwyżej {DescriptionMaxLength} znaków.");
        }

        if (string.IsNullOrEmpty(city))
        {
            errors.Add("city", "Miasto jest wymagane.");
        }
        else if (city.Length > CityMaxLength)
        {
            errors.Add("city", $"Nazwa miasta może mieć najwyżej {CityMaxLength} znaków.");
        }

        if (string.IsNullOrEmpty(request.Category))
        {
            errors.Add("category", "Kategoria jest wymagana.");
        }
        else if (!OfferCategories.IsKnown(request.Category))
        {
            errors.Add("category", OfferCategories.UnknownMessage);
        }

        if (request.SalaryMin < 0)
        {
            errors.Add("salaryMin", "Wynagrodzenie nie może być ujemne.");
        }

        if (request.SalaryMax < 0)
        {
            errors.Add("salaryMax", "Wynagrodzenie nie może być ujemne.");
        }
        else if (request.SalaryMin > request.SalaryMax)
        {
            errors.Add("salaryMax", "Wynagrodzenie maksymalne nie może być niższe niż minimalne.");
        }

        content = errors.IsEmpty
            ? new OfferContent(title!, description!, city!, request.Category!, request.SalaryMin, request.SalaryMax)
            : null;
        return content is not null;
    }
}
