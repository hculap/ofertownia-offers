using Ofertownia.Offers.Contracts;

namespace Ofertownia.Offers.UnitTests;

public sealed class OfferValidatorTests
{
    private static OfferRequest ValidRequest() => new()
    {
        Title = "Programista .NET",
        Description = "Szukamy osoby do zespołu produktowego.",
        City = "Warszawa",
        Category = "it",
        SalaryMin = 9000,
        SalaryMax = 12000,
    };

    [Test]
    public void Valid_request_produces_trimmed_content()
    {
        var request = ValidRequest() with { Title = "  Programista .NET  ", City = " Kraków " };

        var valid = OfferValidator.TryValidate(request, out var content, out var errors);

        Assert.That(valid, Is.True);
        Assert.That(errors.IsEmpty, Is.True);
        Assert.That(content, Is.EqualTo(new OfferContent(
            "Programista .NET", "Szukamy osoby do zespołu produktowego.", "Kraków", "it", 9000, 12000)));
    }

    [Test]
    public void Salaries_are_optional()
    {
        var request = ValidRequest() with { SalaryMin = null, SalaryMax = null };

        Assert.That(OfferValidator.TryValidate(request, out _, out _), Is.True);
    }

    [Test]
    public void Missing_fields_are_reported_one_message_per_field()
    {
        var valid = OfferValidator.TryValidate(new OfferRequest(), out var content, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(content, Is.Null);
        Assert.That(errors.ToDictionary().Keys, Is.EquivalentTo(new[] { "title", "description", "city", "category" }));
    }

    [TestCase("Kurs")]
    [TestCase("    Kurs    ")]
    public void Title_shorter_than_five_characters_is_rejected(string title)
    {
        AssertSingleError(ValidRequest() with { Title = title }, "title", "Tytuł musi mieć od 5 do 120 znaków.");
    }

    [Test]
    public void Title_longer_than_120_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Title = new string('a', 121) }, "title", "Tytuł musi mieć od 5 do 120 znaków.");
    }

    [Test]
    public void Description_longer_than_5000_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { Description = new string('a', 5001) }, "description",
            "Opis może mieć najwyżej 5000 znaków.");
    }

    [Test]
    public void City_longer_than_60_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { City = new string('a', 61) }, "city",
            "Nazwa miasta może mieć najwyżej 60 znaków.");
    }

    [TestCase("gastronomia")]
    [TestCase("IT")]
    public void Unknown_category_is_rejected(string category)
    {
        AssertSingleError(ValidRequest() with { Category = category }, "category", OfferCategories.UnknownMessage);
    }

    [Test]
    public void Negative_salary_is_rejected()
    {
        AssertSingleError(ValidRequest() with { SalaryMin = -1 }, "salaryMin", "Wynagrodzenie nie może być ujemne.");
    }

    [Test]
    public void Minimum_salary_above_maximum_is_rejected()
    {
        AssertSingleError(ValidRequest() with { SalaryMin = 12000, SalaryMax = 9000 }, "salaryMax",
            "Wynagrodzenie maksymalne nie może być niższe niż minimalne.");
    }

    private static void AssertSingleError(OfferRequest request, string field, string message)
    {
        var valid = OfferValidator.TryValidate(request, out _, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]> { [field] = [message] }));
    }
}
