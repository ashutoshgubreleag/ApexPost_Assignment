using ApexPost.Observability;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.UnitTests;

/// <summary>Week 6 A5: the proof that secrets and personal data never reach a sink.</summary>
public sealed class SensitiveDataEnricherTests
{
    private const string FakeJwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ0ZXN0In0.c2lnbmF0dXJl";

    private sealed class CaptureSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private static string Render(Action<ILogger> write)
    {
        var sink = new CaptureSink();
        using var logger = new LoggerConfiguration().Enrich.With<SensitiveDataEnricher>().WriteTo.Sink(sink).CreateLogger();
        write(logger);
        var logged = Assert.Single(sink.Events);
        return string.Join(' ', logged.Properties.Select(p => $"{p.Key}={p.Value}"));
    }

    [Fact]
    public void DestructuredObject_HasSecretsAndPersonalDataMasked()
    {
        var request = new
        {
            Password = "hunter2",
            ApiKey = "partner-key-123",
            AccessToken = "abc.def",
            RecipientName = "Ada Lovelace",
            RecipientPhone = "+61 400 000 111",
            City = "Melbourne",
        };

        var output = Render(log => log.Information("Received {@Request}", request));

        foreach (var secret in new[] { "hunter2", "partner-key-123", "abc.def", "Ada Lovelace", "400 000 111" })
        {
            Assert.DoesNotContain(secret, output, StringComparison.Ordinal);
        }

        Assert.Contains("Melbourne", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("header was Bearer abcdef123456", "abcdef123456")]
    [InlineData("Server=.;User Id=sa;Password=S3cret!;", "S3cret!")]
    [InlineData("signed in admin@apexpost.test", "admin@apexpost.test")]
    [InlineData("token " + FakeJwt, FakeJwt)]
    public void PlainStrings_AreMaskedByShape(string value, string secret)
    {
        var output = Render(log => log.Information("Note {Note}", value));

        Assert.DoesNotContain(secret, output, StringComparison.Ordinal);
        Assert.Contains(SensitiveDataEnricher.Mask, output, StringComparison.Ordinal);
    }

    [Fact]
    public void ServerListeningUrl_IsNotMistakenForAPostalAddress()
    {
        var output = Render(log => log.Information("Now listening on: {address}", "https://localhost:7153"));

        Assert.Contains("localhost:7153", output, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryKeys_AreChecked()
    {
        var headers = new Dictionary<string, string> { ["Authorization"] = "Basic Zm9vOmJhcg==" };

        var output = Render(log => log.Information("Headers {@Headers}", headers));

        Assert.DoesNotContain("Zm9vOmJhcg", output, StringComparison.Ordinal);
    }
}
