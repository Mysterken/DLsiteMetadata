using Xunit;

namespace DLsiteMetadata.Tests;

public class ProductUrlTests
{
    [Theory]
    [InlineData("https://www.dlsite.com/maniax/work/=/product_id/RJ01034407.html")]
    [InlineData("https://www.dlsite.com/girls/work/=/product_id/RJ01723044.html")]
    public void Keeps_a_product_url_of_any_site(string url)
    {
        Assert.Equal(url, DLsiteScrapper.FindProductUrl(url));
    }

    [Theory]
    [InlineData("RJ150726", "RJ150726")]
    [InlineData("RJ01005844", "RJ01005844")]
    [InlineData("[RJ01005844] Some title", "RJ01005844")]
    public void Finds_a_work_id(string text, string id)
    {
        Assert.Equal($"https://www.dlsite.com/home/work/=/product_id/{id}.html", DLsiteScrapper.FindProductUrl(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("Some title")]
    [InlineData("RJ1234567")]
    [InlineData("https://example.com/")]
    public void Anything_else_has_to_be_searched(string text)
    {
        Assert.Null(DLsiteScrapper.FindProductUrl(text));
    }
}
