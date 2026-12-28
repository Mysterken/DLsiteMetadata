using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using DLsiteMetadata.Enums;
using DLsiteMetadata.Exceptions;
using DLsiteMetadata.Tests.TestSupport;
using Xunit;

namespace DLsiteMetadata.Tests;

public class RestrictedAccessNoticeTests
{
    private const string NoticeUrl = "https://www.dlsite.com/home/restricted-access-notice";

    private const string NoticePage =
        "<html><head><title>Notice | DLsite</title></head><body>Due to unforeseen circumstances, we have " +
        "temporarily restricted access to our services from certain regions.</body></html>";

    private static Task Search(StubHttpHandler handler) =>
        new DLsiteScrapper(new NullLogger(), handler).ScrapSearchPage("maniax", "ASMR", 10);

    private static DLsiteProductApi Api(StubHttpHandler handler) => new(new NullLogger(), handler.CreateClient());

    [Fact]
    public async Task Search_reports_the_blocked_region()
    {
        var handler = new StubHttpHandler().RespondFrom(NoticeUrl, NoticePage);

        var ex = await Assert.ThrowsAsync<RegionBlockedException>(() => Search(handler));

        Assert.Contains("region", ex.Message);
    }

    [Fact]
    public async Task Search_without_results_is_not_a_blocked_region()
    {
        var handler = new StubHttpHandler().Respond(HttpStatusCode.OK, "<html><body>No results</body></html>");

        var results = await new DLsiteScrapper(new NullLogger(), handler).ScrapSearchPage("maniax", "ASMR", 10);

        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_still_fails_on_an_http_error()
    {
        var handler = new StubHttpHandler().Respond(HttpStatusCode.InternalServerError, "oops");

        await Assert.ThrowsAsync<HttpRequestException>(() => Search(handler));
    }

    [Fact]
    public async Task Work_page_fallback_reports_the_blocked_region()
    {
        var handler = new StubHttpHandler()
            .Respond(HttpStatusCode.InternalServerError, "oops")
            .RespondFrom(NoticeUrl, NoticePage);

        await Assert.ThrowsAsync<RegionBlockedException>(() =>
            Api(handler).FetchProductAsync("RJ01034407", "maniax", SupportedLanguages.en_US));
    }

    [Fact]
    public async Task Reads_the_work_page_when_only_the_api_is_blocked()
    {
        var handler = new StubHttpHandler()
            .RespondFrom(NoticeUrl, NoticePage)
            .Respond(HttpStatusCode.OK, Fixture.Text("page_payload_cg_en.html"));

        var product = await Api(handler).FetchProductAsync("RJ01034407", "maniax", SupportedLanguages.en_US);

        Assert.Equal("RJ01034407", (string)product["product_id"]);
    }
}
