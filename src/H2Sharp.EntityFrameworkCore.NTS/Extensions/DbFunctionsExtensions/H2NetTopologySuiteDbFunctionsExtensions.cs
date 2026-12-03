// ReSharper disable once CheckNamespace

namespace Microsoft.EntityFrameworkCore;

/// <summary>
///     Provides NetTopologySuite functions on <see cref="DbFunctions" />. H2 has no spatial SQL
///     functions, so the provider registers these functions and translates the calls to them.
/// </summary>
public static class H2NetTopologySuiteDbFunctionsExtensions
{
    /// <summary>
    ///     Returns a copy of the geometry with the Z coordinate removed.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="geometry">The geometry.</param>
    public static Geometry Force2D(this DbFunctions _, Geometry geometry)
        => throw new InvalidOperationException(CoreStrings.FunctionOnClient(nameof(Force2D)));

    /// <summary>
    ///     Returns the distance between two geometries.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    /// <param name="useSpheroid">
    ///     Whether to use a spheroid; the H2 provider uses the planar NTS distance for both values.
    /// </param>
    public static double Distance(
        this DbFunctions _,
        Geometry geometry1,
        Geometry geometry2,
        bool useSpheroid = false)
        => throw new InvalidOperationException(CoreStrings.FunctionOnClient(nameof(Distance)));

    /// <summary>
    ///     Returns the KNN distance between two geometries. H2 has no KNN index operator; the
    ///     planar distance is the same measure.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    public static double DistanceKnn(this DbFunctions _, Geometry geometry1, Geometry geometry2)
        => throw new InvalidOperationException(CoreStrings.FunctionOnClient(nameof(DistanceKnn)));

    /// <summary>
    ///     Returns whether two geometries are within the given distance.
    /// </summary>
    /// <param name="_">The <see cref="DbFunctions" /> instance.</param>
    /// <param name="geometry1">The first geometry.</param>
    /// <param name="geometry2">The second geometry.</param>
    /// <param name="distance">The distance.</param>
    /// <param name="useSpheroid">
    ///     Whether to use a spheroid; the H2 provider uses the planar NTS distance for both values.
    /// </param>
    public static bool IsWithinDistance(
        this DbFunctions _,
        Geometry geometry1,
        Geometry geometry2,
        double distance,
        bool useSpheroid = false)
        => throw new InvalidOperationException(CoreStrings.FunctionOnClient(nameof(IsWithinDistance)));
}
