using System.Text.Json.Serialization;
using TheFipster.Aviation.Domain.Geo;
using TheFipster.Aviation.Modules.Flog.Components;

namespace TheFipster.Aviation.Modules.Flog.Model
{
    internal class UriLocation : Location
    {
        public UriLocation(GeoTag item, int flightNumber) : base(item)
        {
            Uri = MetaInformation.GenerateScreenshotUrl(item.Screenshot, flightNumber);
        }

        [JsonPropertyName("uri")]
        public string Uri { get; set; }
    }
}
