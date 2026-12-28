using AcudeMonitor.Simulator.World;

namespace AcudeMonitor.Simulator.Navigation;

public static class CoordinateConverter
{
    private const double MetersPerDegreeLatitude = 110574;
    private const double MetersPerDegreeLongitude = 111320;

    public static LocalPoint ConvertToLocalPoint(
        GeoPoint geoPoint,
        GeoPoint referencePoint)
    {
        double latitudeRadians =
            referencePoint.Latitude * Math.PI / 180;

        double metersPerDegreeLongitude =
            MetersPerDegreeLongitude * Math.Cos(latitudeRadians);

        double x =
            (geoPoint.Longitude - referencePoint.Longitude) *
            metersPerDegreeLongitude;

        double y =
            (geoPoint.Latitude - referencePoint.Latitude) *
            MetersPerDegreeLatitude;

        return new LocalPoint(x, y);
    }

    public static GeoPoint ConvertToGeoPoint(
        LocalPoint localPoint,
        GeoPoint referencePoint)
    {
        double latitudeRadians =
            referencePoint.Latitude * Math.PI / 180;

        double metersPerDegreeLongitude =
            MetersPerDegreeLongitude * Math.Cos(latitudeRadians);

        double latitude =
            referencePoint.Latitude +
            localPoint.Y / MetersPerDegreeLatitude;

        double longitude =
            referencePoint.Longitude +
            localPoint.X / metersPerDegreeLongitude;

        return new GeoPoint(latitude, longitude);
    }
}
