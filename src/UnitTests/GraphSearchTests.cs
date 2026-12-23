using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Scrap.Common.Graphs;
using Xunit;

namespace Scrap.Tests.Unit;

public class GraphSearchTests
{
    [Fact]
    public async Task DepthFirstSearch_Test1()
    {
        var adj = new Dictionary<string, string[]>
        {
            ["a"] = ["b", "c"],
            ["b"] = ["a"],
            ["c"] = []
        };
        var dfs = new DepthFirstGraphSearch(Mock.Of<ILogger<DepthFirstGraphSearch>>());
        var result = await dfs.SearchAsync("a", Task.FromResult, s => adj[s].ToAsyncEnumerable()).ToArrayAsync();

        result.Should().BeEquivalentTo("a", "b", "c");
    }
}
