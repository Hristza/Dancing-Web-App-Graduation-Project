using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Infrastructure;

// Проверява, че адресът на изображение е пълен и започва с https://
// (браузърът блокира изображения по http в защитена страница).
[AttributeUsage(AttributeTargets.Property)]
public sealed class HttpsUrlAttribute : ValidationAttribute
{
    public HttpsUrlAttribute() : base("Въведете пълен адрес, започващ с https://")
    {
    }

    public override bool IsValid(object? value) =>
        value is not string text
        || string.IsNullOrWhiteSpace(text)
        || (Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps);
}
