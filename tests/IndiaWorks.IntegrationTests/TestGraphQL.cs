using System.Text.Json;
using Xunit;

namespace IndiaWorks.IntegrationTests;

internal static class TestGraphQL
{
    public static void AssertError(JsonElement response, string code)
    {
        var error = Assert.Single(response.GetProperty("errors").EnumerateArray());
        Assert.Equal(code, error.GetProperty("extensions").GetProperty("code").GetString());
        if (response.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            Assert.All(data.EnumerateObject(), field => Assert.Equal(JsonValueKind.Null, field.Value.ValueKind));
    }
}
