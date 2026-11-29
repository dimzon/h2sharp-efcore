using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.TestModels.InheritanceModel;
using Xunit;

namespace H2Sharp.EntityFrameworkCore.Query;

public class H2TpcSaveChangesAtomicityTest(TPCInheritanceQueryH2Fixture fixture)
    : IClassFixture<TPCInheritanceQueryH2Fixture>
{
    [Fact]
    public async Task Failed_TPC_insert_does_not_leave_a_base_row()
    {
        await using var context = fixture.CreateContext();
        var kiwi = await context.Set<Kiwi>().SingleAsync();
        context.Add(new Eagle
        {
            Species = "Haliaeetus leucocephalus",
            Name = "Bald eagle",
            Group = EagleGroup.Booted,
            EagleId = kiwi.Id
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        Assert.Equal(
            InheritanceData.Instance.Animals.Select(a => a.Name),
            context.Set<Animal>().OrderBy(a => a.Species).Select(a => a.Name).ToList());
    }
}
