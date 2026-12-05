using System.Text.Json.Serialization;

namespace Maqloub.Models;

/// <summary>
/// Compile-time JSON code for the settings file. Needed because the published app is trimmed,
/// and trimmed apps can't use reflection-based JSON.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(UsageStats))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext;
