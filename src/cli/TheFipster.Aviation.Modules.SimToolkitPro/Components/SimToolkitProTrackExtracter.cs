using TheFipster.Aviation.CoreCli;
using TheFipster.Aviation.Domain.SimToolkitPro;

namespace TheFipster.Aviation.Modules.SimToolkitPro.Components
{
    public class SimToolkitProTrackExtracter
    {
        /// <returns>Null if there is no track or it has no coordinates.</returns>
        public Track? FromText(string? trackedGeoJson)
        {
            if (string.IsNullOrWhiteSpace(trackedGeoJson))
                return null;

            var track = new JsonReader<Track>().FromText(trackedGeoJson);
            var coordinates = track.Features?.FirstOrDefault()?.Geometry?.Coordinates;

            return coordinates?.Count > 0 ? track : null;
        }
    }
}
