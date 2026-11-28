using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace CohEngine.TestSupport;

/// <summary>Source-generated JSON metadata for the Mids reference dump files only the parity tests read.</summary>
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(IReadOnlyList<EnhancedPower>))]
[JsonSerializable(typeof(SetBonusVirtualPower))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata; the fixtures that use it are covered.")]
public sealed partial class MidsDumpJsonContext : JsonSerializerContext;
