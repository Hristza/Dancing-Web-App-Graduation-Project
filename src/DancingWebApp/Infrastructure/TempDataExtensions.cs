using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace DancingWebApp.Infrastructure;

// Съобщения към потребителя, които се показват веднъж след пренасочване (Post/Redirect/Get).
public static class TempDataExtensions
{
    public const string SuccessKey = "Alert.Success";
    public const string ErrorKey = "Alert.Error";

    public static void Success(this ITempDataDictionary tempData, string message) => tempData[SuccessKey] = message;

    public static void Error(this ITempDataDictionary tempData, string message) => tempData[ErrorKey] = message;
}
