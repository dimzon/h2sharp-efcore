using H2Sharp.EntityFrameworkCore.TestUtilities;

using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class AdHocAdvancedMappingsQueryH2Test : AdHocAdvancedMappingsQueryRelationalTestBase
{
    protected override ITestStoreFactory TestStoreFactory
        => H2TestStoreFactory.Instance;

    // The PG guards below expect exceptions this provider does not produce.
    public override Task Query_generates_correct_datetime2_parameter_definition(int? fractionalSeconds, string postfix)
        => base.Query_generates_correct_datetime2_parameter_definition(fractionalSeconds, postfix);

    public override Task Query_generates_correct_datetimeoffset_parameter_definition(int? fractionalSeconds, string postfix)
        => base.Query_generates_correct_datetimeoffset_parameter_definition(fractionalSeconds, postfix);

    public override Task Projecting_one_of_two_similar_complex_types_picks_the_correct_one()
        => base.Projecting_one_of_two_similar_complex_types_picks_the_correct_one();

    public override Task Projecting_expression_with_converter_with_closure(bool async)
        => base.Projecting_expression_with_converter_with_closure(async);

    public override Task Projecting_property_with_converter_with_closure(bool async)
        => base.Projecting_property_with_converter_with_closure(async);

    public override Task Projecting_property_with_converter_without_closure(bool async)
        => base.Projecting_property_with_converter_without_closure(async);
}
