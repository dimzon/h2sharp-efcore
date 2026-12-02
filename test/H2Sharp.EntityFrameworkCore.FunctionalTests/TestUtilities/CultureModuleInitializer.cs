using System.Globalization;
using System.Runtime.CompilerServices;

namespace H2Sharp.EntityFrameworkCore.TestUtilities;

internal static class CultureModuleInitializer
{
    // xUnit converts string InlineData arguments on its own work items, before any test class
    // constructor or TestEnvironment static constructor runs. Set the default for all threads so
    // decimal literals such as "0.0" are read with a dot on a machine whose OS culture uses a
    // comma.
    [ModuleInitializer]
    internal static void Initialize()
        => CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
}
