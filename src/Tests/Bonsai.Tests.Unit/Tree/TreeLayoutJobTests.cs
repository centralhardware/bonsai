using Bonsai.Areas.Admin.Logic.Tree;
using Bonsai.Code.Services.Graphviz;
using Bonsai.Code.Services.Jobs;
using Bonsai.Data.Models;
using Bonsai.Tests.Common;
using Bonsai.Tests.Unit.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bonsai.Tests.Unit.Tree;

[Collection(DynamicConfigCollection.Name)]
public class TreeLayoutJobTests
{
    [Fact]
    public async Task Job_rebuilds_the_trees_only_when_their_data_changes()
    {
        var fake = new FakeGraphvizService();
        await using var ts = await TestServices.CreateAsync(DbTemplate.Seeded, s => s.AddSingleton<IGraphvizService>(fake));

        await RunJobAsync(ts);
        var initial = await GetLayoutIdsAsync(ts);
        Assert.NotEmpty(initial);

        // the description is not shown on the tree
        await EditPersonAsync(ts, x => x.Description += " Edited.");
        var calls = fake.Calls;
        await RunJobAsync(ts);
        Assert.Equal(calls, fake.Calls);
        Assert.Equal(initial, await GetLayoutIdsAsync(ts));

        // the title is
        await EditPersonAsync(ts, x => x.Title += " Edited");
        await RunJobAsync(ts);
        Assert.True(fake.Calls > calls);
        Assert.Empty(initial.Intersect(await GetLayoutIdsAsync(ts)));
    }

    private static async Task RunJobAsync(TestServices ts)
    {
        using var scope = ts.CreateScope();
        IJob job = scope.ServiceProvider.GetRequiredService<TreeLayoutJob>();
        await job.ExecuteAsync(null, TestContext.Current.CancellationToken);
    }

    private static async Task EditPersonAsync(TestServices ts, Action<Page> edit)
    {
        await using var db = ts.Database.CreateContext();
        var page = await db.Pages.OrderBy(x => x.Key).FirstAsync(x => x.Type == PageType.Person && !x.IsDeleted);
        edit(page);
        await db.SaveChangesAsync();
    }

    private static async Task<List<Guid>> GetLayoutIdsAsync(TestServices ts)
    {
        await using var db = ts.Database.CreateContext();
        return await db.TreeLayouts.Select(x => x.Id).OrderBy(x => x).ToListAsync();
    }
}
