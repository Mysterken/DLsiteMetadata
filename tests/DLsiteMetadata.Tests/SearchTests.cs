using System.Net;
using System.Threading.Tasks;
using DLsiteMetadata.Tests.TestSupport;
using Xunit;

namespace DLsiteMetadata.Tests;

public class SearchTests
{
    [Theory]
    [InlineData("ASMR RPG", "/keyword/ASMR+RPG/")]
    [InlineData("Fate/stay night", "/keyword/Fate%2Fstay+night/")]
    [InlineData("C#", "/keyword/C%23/")]
    [InlineData("A&B", "/keyword/A%26B/")]
    [InlineData("100%", "/keyword/100%25/")]
    [InlineData("1+1?", "/keyword/1%2B1%3F/")]
    public async Task Escapes_the_query(string query, string expected)
    {
        var handler = new StubHttpHandler().Respond(HttpStatusCode.OK, "<html></html>");

        await new DLsiteScrapper(new NullLogger(), handler).ScrapSearchPage("maniax", query);

        Assert.Contains(expected, Assert.Single(handler.Requests).RequestUri.AbsoluteUri);
    }

    [Fact]
    public async Task Reads_the_works_and_leaves_out_rows_without_one()
    {
        const string url = "https://www.dlsite.com/maniax/work/=/product_id/RJ01005844.html";
        var handler = new StubHttpHandler().Respond(HttpStatusCode.OK,
            $@"<table class=""work_1col_table n_worklist""><tr><td>ad</td></tr><tr><td>
                <div class=""work_name""><a href=""{url}""> A title </a></div>
                <div class=""work_text"">A text</div></td></tr></table>");

        var work = Assert.Single(await new DLsiteScrapper(new NullLogger(), handler).ScrapSearchPage("maniax", "a"));

        Assert.Equal("A title", work.Title);
        Assert.Equal(url, work.Link);
        Assert.Equal("A text", work.Excerpt);
    }
}
