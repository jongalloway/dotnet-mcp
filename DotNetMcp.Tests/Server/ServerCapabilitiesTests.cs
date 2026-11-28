using System.Text.Json;
using DotNetMcp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol;
using Xunit;

namespace DotNetMcp.Tests;

public class ServerCapabilitiesTests
{
    private readonly DotNetCliTools _tools;
    private readonly ILogger<DotNetCliTools> _logger;
    private readonly ConcurrencyManager _concurrencyManager;

    public ServerCapabilitiesTests()
    {
        _logger = NullLogger<DotNetCliTools>.Instance;
        _concurrencyManager = new ConcurrencyManager();
        _tools = new DotNetCliTools(
            _logger,
            _concurrencyManager,
            new ProcessSessionManager(),
            tokenSavingsAccumulator: new TokenSavingsAccumulator(),
            tokenSavingsEstimator: new TokenSavingsEstimator());
    }

    [Fact]
    public async Task DotnetServerCapabilities_ReturnsValidJson()
    {
        // Act
        var result = await _tools.DotnetServerCapabilities();

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result.Content);

        // Verify it's valid JSON by parsing it
        var doc = JsonDocument.Parse(result.GetText());
        Assert.NotNull(doc);
    }

    [Fact]
    public async Task DotnetServerCapabilities_ContainsRequiredFields()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var root = jsonDoc.RootElement;

        // Assert - Check all required top-level fields exist
        Assert.True(root.TryGetProperty("serverVersion", out _));
        Assert.True(root.TryGetProperty("protocolVersion", out _));
        Assert.True(root.TryGetProperty("supportedCategories", out _));
        Assert.True(root.TryGetProperty("supports", out _));
        Assert.True(root.TryGetProperty("sdkVersions", out _));
    }

    [Fact]
    public async Task DotnetServerCapabilities_ServerVersion_IsNotEmpty()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var serverVersion = jsonDoc.RootElement.GetProperty("serverVersion").GetString();

        // Assert
        Assert.NotNull(serverVersion);
        Assert.NotEmpty(serverVersion);
    }

    [Fact]
    public async Task DotnetServerCapabilities_ProtocolVersion_IsCorrect()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var protocolVersion = jsonDoc.RootElement.GetProperty("protocolVersion").GetString();

        // Assert
        Assert.Equal("2026-07-28", protocolVersion);
    }

    [Fact]
    public async Task DotnetServerCapabilities_SupportedCategories_ContainsExpectedCategories()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var categories = jsonDoc.RootElement
            .GetProperty("supportedCategories")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();

        // Assert
        Assert.NotEmpty(categories);
        Assert.Contains("template", categories);
        Assert.Contains("project", categories);
        Assert.Contains("package", categories);
        Assert.Contains("solution", categories);
        Assert.Contains("sdk", categories);
        Assert.Contains("security", categories);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_StructuredErrors_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var structuredErrors = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("structuredErrors")
            .GetBoolean();

        // Assert
        Assert.True(structuredErrors);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_MachineReadable_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var machineReadable = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("machineReadable")
            .GetBoolean();

        // Assert
        Assert.True(machineReadable);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_Cancellation_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var cancellation = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("cancellation")
            .GetBoolean();

        // Assert
        Assert.True(cancellation);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_Telemetry_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var telemetry = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("telemetry")
            .GetBoolean();

        // Assert - Telemetry is enabled via SDK v0.6+ (request duration logging, OpenTelemetry semantic conventions)
        Assert.True(telemetry);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_TokenSavings_IsTrue()
    {
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var tokenSavings = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("tokenSavings")
            .GetBoolean();

        Assert.True(tokenSavings);
    }

    [Fact]
    public async Task DotnetServerCapabilities_SdkVersions_ContainsInstalledSdks()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var installed = jsonDoc.RootElement
            .GetProperty("sdkVersions")
            .GetProperty("installed")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();

        // Assert - At least one SDK should be installed (the one we're using to run tests)
        Assert.NotEmpty(installed);
        foreach (var sdk in installed)
        {
            Assert.NotNull(sdk);
            Assert.NotEmpty(sdk);
        }
    }

    [Theory]
    [InlineData("2026-11-09", "net10.0")]
    [InlineData("2026-11-10", "net11.0")]
    [InlineData("2026-11-11", "net11.0")]
    public async Task DotnetServerCapabilities_SdkVersions_Recommended_TracksGa(string date, string expected)
    {
        // Act
        var result = (await _tools.DotnetServerCapabilitiesCoreAsync(asOf: DateOnly.Parse(date))).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var recommended = jsonDoc.RootElement
            .GetProperty("sdkVersions")
            .GetProperty("recommended")
            .GetString();

        // Assert
        Assert.Equal(expected, recommended);
    }

    [Fact]
    public async Task DotnetServerCapabilities_SdkVersions_Lts_IsNet100()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilitiesCoreAsync(asOf: new DateOnly(2026, 11, 11))).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var lts = jsonDoc.RootElement
            .GetProperty("sdkVersions")
            .GetProperty("lts")
            .GetString();

        // Assert
        Assert.Equal("net10.0", lts);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_AsyncTasks_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var asyncTasks = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("asyncTasks")
            .GetBoolean();

        // Assert - MCP Task support enabled with MCP SDK v1.2.0 fix for DI scope lifetime bug
        Assert.True(asyncTasks);
    }

    [Fact]
    public async Task DotnetServerCapabilities_Supports_Completions_IsTrue()
    {
        // Act
        var result = (await _tools.DotnetServerCapabilities()).GetText();
        var jsonDoc = JsonDocument.Parse(result);
        var completions = jsonDoc.RootElement
            .GetProperty("supports")
            .GetProperty("completions")
            .GetBoolean();

        // Assert - Completion handler is registered via WithCompleteHandler in Program.cs
        Assert.True(completions);
    }

    [Theory]
    [InlineData("2026-11-09", "net10.0")]
    [InlineData("2026-11-10", "net11.0")]
    public async Task DotnetServerCapabilities_JsonSchema_MatchesExpectedStructure(string date, string recommended)
    {
        // Act
        var result = (await _tools.DotnetServerCapabilitiesCoreAsync(asOf: DateOnly.Parse(date))).GetText();

        // Deserialize to the actual ServerCapabilities object to verify schema
        var capabilities = JsonSerializer.Deserialize<ServerCapabilities>(result, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = false
        });

        // Assert
        Assert.NotNull(capabilities);
        Assert.NotNull(capabilities!.ServerVersion);
        Assert.NotEmpty(capabilities.ServerVersion);
        Assert.Equal("2026-07-28", capabilities.ProtocolVersion);
        Assert.NotEmpty(capabilities.SupportedCategories);
        Assert.NotNull(capabilities.Supports);
        Assert.True(capabilities.Supports.StructuredErrors);
        Assert.True(capabilities.Supports.MachineReadable);
        Assert.True(capabilities.Supports.Cancellation);
        Assert.True(capabilities.Supports.Telemetry);
        Assert.True(capabilities.Supports.AsyncTasks);
        Assert.True(capabilities.Supports.Prompts);
        Assert.True(capabilities.Supports.Elicitation);
        Assert.True(capabilities.Supports.Completions);
        Assert.NotNull(capabilities.SdkVersions);
        Assert.NotEmpty(capabilities.SdkVersions.Installed);
        Assert.Equal(recommended, capabilities.SdkVersions.Recommended);
        Assert.Equal("net10.0", capabilities.SdkVersions.Lts);
    }

    [Fact]
    public async Task DotnetServerInfo_ReturnsHumanReadableText()
    {
        // Act
        var result = (await _tools.DotnetServerInfo()).GetText();

        // Assert
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        Assert.Contains("=== .NET MCP Server Capabilities ===", result);
        Assert.Contains("FEATURES:", result);
        Assert.Contains("CONSOLIDATED TOOLS:", result);
        Assert.Contains("UTILITY TOOLS:", result);
        Assert.Contains("CONCURRENCY SAFETY:", result);
    }
}
