using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AngleSharp;
using AngleSharp.Extensions;
using DLsiteMetadata.Enums;
using Playnite.SDK;

namespace DLsiteMetadata;

/// <param name="searchObserver">Lets tests see or script the answer to a search request; not used by the plugin.</param>
public class DLsiteScrapper(ILogger logger, DelegatingHandler searchObserver = null)
{
    private const SupportedLanguages DefaultLanguage = SupportedLanguages.en_US;

    public const string SiteBaseUrl = "https://www.dlsite.com/";

    private static readonly Regex ProductUrlRegex = new(
        @"dlsite\.com/(?<site>[a-z][a-z0-9-]*)/work/=/product_id/(?<id>[A-Z]{2}\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WorkIdRegex = new(@"(?:RJ|RE|BJ|VJ)(?:\d{8}|\d{6})(?!\d)", RegexOptions.Compiled);

    /// <summary>
    ///     The product page a game name or link stands for: a product URL as it is, or the page of the work ID the
    ///     text holds. <c>null</c> when it holds neither.
    /// </summary>
    public static string FindProductUrl(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (ProductUrlRegex.IsMatch(text)) return text;

        // The API names the right site when the work does not belong to this one.
        var id = WorkIdRegex.Match(text);
        return id.Success ? $"{SiteBaseUrl}home/work/=/product_id/{id.Value}.html" : null;
    }

    /// <summary>
    ///     Gets a product's metadata through DLsite's product API (see <see cref="DLsiteProductApi" />).
    /// </summary>
    /// <param name="url">A DLsite product page URL, it only provides the product ID and the site it was found on.</param>
    /// <exception cref="Exceptions.ProductUnavailableException">The product does not exist or cannot be bought here.</exception>
    public async Task<DLsiteScrapperResult> ScrapGamePage(
        string url,
        SupportedLanguages language = DefaultLanguage,
        string categoryMappingTarget = "Genres"
    )
    {
        var match = ProductUrlRegex.Match(url ?? string.Empty);
        if (!match.Success) throw new ArgumentException($"Not a DLsite product URL: {url}", nameof(url));

        var productId = match.Groups["id"].Value.ToUpperInvariant();
        var site = match.Groups["site"].Value.ToLowerInvariant();

        var product = await new DLsiteProductApi(logger).FetchProductAsync(productId, site, language);

        return DLsiteProductMapper.Map(product, language, categoryMappingTarget);
    }

    /// <exception cref="Exceptions.RegionBlockedException">DLsite blocks the region of the user.</exception>
    public async Task<List<DLsiteSearchResult>> ScrapSearchPage(
        string searchCategory,
        string query,
        int maxSearchResults = 30,
        SupportedLanguages language = DefaultLanguage,
        bool includeAiGeneratedWorks = false
    )
    {
        var aiFilter = includeAiGeneratedWorks ? "/work_category[4]/ai" : string.Empty;

        var searchUrl = searchCategory switch
        {
            "maniax" =>
                "{0}/fsr/=/language/jp/sex_category[0]/male/keyword/{1}/work_category[0]/doujin/work_category[1]/books/work_category[2]/pc/work_category[3]/app" +
                aiFilter + "/order[0]/trend/options_and_or/and/per_page/{2}/show_type/1/from/fs.header/?locale={3}",
            "home" =>
                "{0}/fsr/=/language/jp/keyword/{1}/age_category[0]/general/work_category[0]/doujin/work_category[1]/pc/work_category[2]/app" +
                aiFilter + "/order[0]/trend/options_and_or/and/per_page/{2}/show_type/1/from/fs.header/?locale={3}",
            "soft" =>
                "{0}/fsr/=/language/jp/keyword/{1}/age_category[0]/general/work_category[0]/pc" + aiFilter +
                "/order[0]/trend/options_and_or/and/per_page/{2}/from/fs.header/?locale={3}",
            "pro" =>
                "{0}/fsr/=/language/jp/sex_category[0]/male/keyword/{1}/work_category[0]/pc" + aiFilter +
                "/order[0]/trend/options_and_or/and/per_page/{2}/show_type/1/from/fs.header/?locale={3}",
            _ =>
                "{0}/fsr/=/language/jp/keyword/{1}/age_category[0]/general/work_category[0]/doujin/work_category[1]/pc/work_category[2]/app" +
                aiFilter + "/order[0]/trend/options_and_or/and/per_page/{2}/show_type/1/from/fs.header/?locale={3}"
        };

        // Unescaped, characters like / # & % cut the query short or make DLsite refuse it.
        query = Uri.EscapeDataString(query ?? string.Empty).Replace("%20", "+");

        searchUrl = string.Format(searchUrl, searchCategory, query, maxSearchResults, language.ToString());

        var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        var baseUri = new Uri(SiteBaseUrl);

        handler.CookieContainer.Add(baseUri, new Cookie("locale", language.ToString(), "/", ".dlsite.com"));
        handler.CookieContainer.Add(baseUri, new Cookie("loginchecked", "1", "/", ".dlsite.com"));

        if (searchObserver != null) searchObserver.InnerHandler = handler;

        using var client = new HttpClient(searchObserver ?? (HttpMessageHandler)handler);
        using var response = await client.GetAsync(SiteBaseUrl + searchUrl);
        RestrictedAccessNotice.ThrowIfServed(response);
        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadAsStringAsync();

        var context = BrowsingContext.New(Configuration.Default);
        var document = await context.OpenAsync(req => req.Content(responseBody));

        var searchResults = new List<DLsiteSearchResult>();

        var searchResultsTable = document.QuerySelector(".work_1col_table.n_worklist");

        if (searchResultsTable is null) return searchResults;

        var searchResultsRows = searchResultsTable.QuerySelectorAll("tr");

        searchResults.AddRange(from row in searchResultsRows
            let title = row.QuerySelector(".work_name a")?.Text().Trim()
            let link = row.QuerySelector(".work_name a")?.GetAttribute("href")
            let excerpt = row.QuerySelector(".work_text")?.Text().Trim()
            where !string.IsNullOrEmpty(link)
            select new DLsiteSearchResult { Title = title, Link = link, Excerpt = excerpt });

        return searchResults;
    }
}
