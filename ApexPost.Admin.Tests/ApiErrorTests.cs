using ApexPost.Admin.Services;

namespace ApexPost.Admin.Tests;

/// <summary>How API failures are presented to the administrator (B3).</summary>
public sealed class ApiErrorTests
{
    [Fact]
    public void ValidationProblem_ListsEveryFieldMessage()
    {
        var error = ApiError.From(400, """{"title":"Invalid","errors":{"WeightKg":["Weight must be between 0.1 and 70 kg."],"City":["Required."]},"traceId":"abc"}""");

        Assert.Equal(["WeightKg: Weight must be between 0.1 and 70 kg.", "City: Required."], error.FieldErrors);
        Assert.Equal("abc", error.TraceId);
    }

    [Theory]
    [InlineData(401, "Signed out")]
    [InlineData(403, "Not allowed")]
    [InlineData(404, "Not found")]
    [InlineData(409, "Conflict")]
    [InlineData(429, "Too many attempts")]
    [InlineData(500, "Something went wrong")]
    public void EachStatus_HasItsOwnHeading(int status, string title)
    {
        var error = ApiError.From(status, null);

        Assert.Equal(title, error.Title);
        Assert.NotEmpty(error.Message);
    }

    [Fact]
    public void ProblemDetail_IsShown()
    {
        var error = ApiError.From(409, """{"detail":"A shipment with tracking number APX-10000001 already exists."}""");

        Assert.Equal("A shipment with tracking number APX-10000001 already exists.", error.Message);
    }

    [Fact]
    public void NonJsonBody_IsNeverEchoed()
    {
        var error = ApiError.From(500, "<html><script>alert(1)</script></html>");

        Assert.DoesNotContain("script", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
