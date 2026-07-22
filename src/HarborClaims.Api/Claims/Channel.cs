using System.Text.Json;
using System.Text.Json.Serialization;

namespace HarborClaims.Api.Claims;

// Where a first notice of loss arrived from. Recorded on every source report so a
// merged claim's trail says which channel each report came in on (NFR-07).
//
// Unknown is the default: Channel is an ADDITIVE field on POST /claims, so a caller
// that has not been updated yet still gets its loss recorded rather than rejected.
[JsonConverter(typeof(ChannelJsonConverter))]
public enum Channel
{
    Unknown = 0,
    Portal,
    Phone,
    Email,
}

// Serializes as the lowercase wire values the spec names (portal | phone | email);
// reads them back case-insensitively.
public sealed class ChannelJsonConverter : JsonStringEnumConverter<Channel>
{
    public ChannelJsonConverter()
        : base(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
    {
    }
}
