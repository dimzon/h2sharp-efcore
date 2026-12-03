using H2Sharp.EntityFrameworkCore.Storage.Internal;
using H2Sharp.EntityFrameworkCore.TestUtilities;

namespace H2Sharp.EntityFrameworkCore.Query;

public class SpatialQueryH2Fixture : SpatialQueryRelationalFixture
{
    // The spatial functions are registered .NET functions, so every connection of the store
    // gets them from the data source.
    protected override ITestStoreFactory TestStoreFactory
        => new H2TestStoreFactory(
            useConnectionString: true,
            configureExtensions: H2NetTopologySuiteUdfs.Register);

    protected override IServiceCollection AddServices(IServiceCollection serviceCollection)
        => base.AddServices(serviceCollection).AddEntityFrameworkH2NetTopologySuite();

    // TODO: #1232
    // protected override bool CanExecuteQueryString => true;
}
