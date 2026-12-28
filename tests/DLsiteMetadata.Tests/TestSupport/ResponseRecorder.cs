using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DLsiteMetadata.Exceptions;
using Xunit;

namespace DLsiteMetadata.Tests.TestSupport;

/// <summary>
///     Passes requests through unchanged and keeps the last response, so that a failing live test can leave behind
///     what DLsite really answered. CI uploads the <c>live-failures</c> folder next to the test assembly.
/// </summary>
public class ResponseRecorder : DelegatingHandler
{
    private string _summary = "No response was received.";
    private byte[] _body;

    public ResponseRecorder()
    {
    }

    public ResponseRecorder(HttpMessageHandler innerHandler) : base(innerHandler)
    {
    }

    /// <summary>
    ///     Runs the checks; when they fail, saves the last response and lets the failure through. A blocked region
    ///     says nothing about DLsite's formats, so it skips the test instead.
    /// </summary>
    public async Task SaveOnFailure(string name, Func<Task> checks)
    {
        try
        {
            await checks();
        }
        catch (RegionBlockedException ex)
        {
            throw new SkipException(ex.Message);
        }
        catch
        {
            Save(name);
            throw;
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // Read before sending: following a redirect replaces the URL of the request.
        var requestedUrl = request.RequestUri.AbsoluteUri;
        var response = await base.SendAsync(request, cancellationToken);

        // Reading the body buffers it, the caller can still read it afterwards.
        _body = await response.Content.ReadAsByteArrayAsync();
        _summary = $"Status: {(int)response.StatusCode} {response.ReasonPhrase}{Environment.NewLine}" +
                   $"Requested URL: {requestedUrl}{Environment.NewLine}" +
                   $"Final URL: {response.RequestMessage.RequestUri.AbsoluteUri}{Environment.NewLine}";

        return response;
    }

    private void Save(string name)
    {
        var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "live-failures");
        Directory.CreateDirectory(folder);

        File.WriteAllText(Path.Combine(folder, name + ".txt"), _summary);
        if (_body != null) File.WriteAllBytes(Path.Combine(folder, name + ".html"), _body);
    }
}
