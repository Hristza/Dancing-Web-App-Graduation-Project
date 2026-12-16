using System.ComponentModel.DataAnnotations;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Account;

namespace DancingWebApp.Tests.Unit;

public class ValidationTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://example.com/logo.png", true)]
    [InlineData("  https://example.com/logo.png  ", true)]
    [InlineData("http://example.com/logo.png", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("logo.png", false)]
    public void HttpsUrl_AcceptsOnlyAbsoluteHttpsAddresses(string? value, bool expected) =>
        Assert.Equal(expected, new HttpsUrlAttribute().IsValid(value));

    [Fact]
    public void Register_RequiresMatchingPasswords()
    {
        var model = new RegisterViewModel
        {
            FirstName = "Иван",
            LastName = "Петров",
            Email = "ivan@example.com",
            Password = "Parola123",
            ConfirmPassword = "Parola124",
            AcceptPrivacy = true
        };

        var error = Assert.Single(Validate(model));

        Assert.Equal("Паролите не съвпадат.", error.ErrorMessage);
        Assert.Contains(nameof(RegisterViewModel.ConfirmPassword), error.MemberNames);
    }

    [Theory]
    [InlineData("не-е-имейл", "Невалиден имейл адрес.")]
    [InlineData("", "Въведете имейл.")]
    public void Register_ValidatesEmail(string email, string expected)
    {
        var model = new RegisterViewModel
        {
            FirstName = "Иван",
            LastName = "Петров",
            Email = email,
            Password = "Parola123",
            ConfirmPassword = "Parola123"
        };

        Assert.Equal(expected, Assert.Single(Validate(model)).ErrorMessage);
    }

    [Fact]
    public void Register_ValidModelHasNoErrors()
    {
        var model = new RegisterViewModel
        {
            FirstName = "Иван",
            LastName = "Петров",
            Email = "ivan@example.com",
            Password = "Parola123",
            ConfirmPassword = "Parola123",
            AcceptPrivacy = true
        };

        Assert.Empty(Validate(model));
    }

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
