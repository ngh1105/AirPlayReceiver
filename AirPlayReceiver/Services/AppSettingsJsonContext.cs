using System.Text.Json.Serialization;

namespace AirPlayReceiver.Services;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ReceiverSettings))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext
{
}
