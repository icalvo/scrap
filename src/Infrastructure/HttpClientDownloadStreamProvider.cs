using Scrap.Domain.Downloads;

namespace Scrap.Infrastructure;

public class HttpClientDownloadStreamProvider(HttpClient httpClient) : IDownloadStreamProvider
{
    public async Task<Stream> GetStreamAsync(Uri url)
    {
        var response = await httpClient.GetAsync(url);
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadAsStreamAsync();
        }

        throw new HttpRequestException(
            $"Could not retrieve {url}. Status code {response.StatusCode}",
            null,
            response.StatusCode);
    }
}
