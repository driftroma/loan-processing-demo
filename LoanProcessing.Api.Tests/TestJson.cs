using System.Text.Json;
using System.Text.Json.Serialization;

namespace LoanProcessing.Api.Tests;

/// <summary>
/// Настройки сериализации для тестов.
/// Должны совпадать с настройками сервера в Program.cs.
/// </summary>
public static class TestJson
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}