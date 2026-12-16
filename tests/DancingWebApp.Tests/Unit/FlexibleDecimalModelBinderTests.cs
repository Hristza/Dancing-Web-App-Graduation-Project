using DancingWebApp.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Primitives;

namespace DancingWebApp.Tests.Unit;

public class FlexibleDecimalModelBinderTests
{
    [Theory]
    [InlineData("12,50", 12.50)]
    [InlineData("12.50", 12.50)]
    [InlineData(" 49 ", 49)]
    [InlineData("1 200,5", 1200.5)]
    public async Task Bind_AcceptsCommaAndDotAsDecimalSeparator(string input, decimal expected)
    {
        var context = CreateContext(typeof(decimal), input);

        await new FlexibleDecimalModelBinder().BindModelAsync(context);

        Assert.True(context.Result.IsModelSet);
        Assert.Equal(expected, context.Result.Model);
    }

    [Fact]
    public async Task Bind_ReportsInvalidNumberInBulgarian()
    {
        var context = CreateContext(typeof(decimal), "десет");

        await new FlexibleDecimalModelBinder().BindModelAsync(context);

        Assert.False(context.Result.IsModelSet);
        var error = Assert.Single(context.ModelState["Price"]!.Errors);
        Assert.Equal("Стойността „десет“ не е валидно число.", error.ErrorMessage);
    }

    [Fact]
    public async Task Bind_EmptyValueIsNullForNullableDecimal()
    {
        var context = CreateContext(typeof(decimal?), "");

        await new FlexibleDecimalModelBinder().BindModelAsync(context);

        Assert.True(context.Result.IsModelSet);
        Assert.Null(context.Result.Model);
    }

    [Fact]
    public void Provider_IsUsedOnlyForDecimals()
    {
        var provider = new FlexibleDecimalModelBinderProvider();

        Assert.IsType<FlexibleDecimalModelBinder>(provider.GetBinder(new TestProviderContext(typeof(decimal?))));
        Assert.Null(provider.GetBinder(new TestProviderContext(typeof(int))));
    }

    private static DefaultModelBindingContext CreateContext(Type type, string value)
    {
        var metadata = new EmptyModelMetadataProvider().GetMetadataForType(type);
        return new DefaultModelBindingContext
        {
            ModelName = "Price",
            ModelMetadata = metadata,
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(
                BindingSource.Query,
                new Microsoft.AspNetCore.Http.QueryCollection(new Dictionary<string, StringValues> { ["Price"] = value }),
                System.Globalization.CultureInfo.InvariantCulture)
        };
    }

    private sealed class TestProviderContext(Type type) : ModelBinderProviderContext
    {
        public override ModelMetadata Metadata { get; } = new EmptyModelMetadataProvider().GetMetadataForType(type);
        public override BindingInfo BindingInfo { get; } = new();
        public override IModelMetadataProvider MetadataProvider { get; } = new EmptyModelMetadataProvider();
        public override IModelBinder CreateBinder(ModelMetadata metadata) => throw new NotSupportedException();
    }
}
