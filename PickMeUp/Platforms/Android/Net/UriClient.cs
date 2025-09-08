using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;


namespace PickMeUp.Platforms.Android.Net
{
    public static class UriClient
    {
        private const string BaseUrlString = "http://10.0.2.2:5157/";

        // Expose the base address as a singleton STRING
        public static string BaseUrl => BaseUrlString;

        // Expose the base address as a singleton URI
        private static readonly Uri _baseUri = new Uri(BaseUrlString, UriKind.Absolute);
        public static Uri BaseUri => _baseUri;

        // Shared handler (socket reuse + decompression)
        private static readonly HttpClientHandler _handler = new()
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            AllowAutoRedirect = true
        };

        // Shared HttpClient for the whole app (singleton)
        private static readonly HttpClient _client = CreateClient();

        public static HttpClient Client => _client;

        private static HttpClient CreateClient()
        {
            var c = new HttpClient(_handler, disposeHandler: false)
            {
                BaseAddress = _baseUri,
                Timeout = TimeSpan.FromSeconds(15)
            };
            c.DefaultRequestHeaders.Accept.Clear();
            c.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            return c;
        }

        // Helper: build absolute URLs from a relative path
        public static Uri Build(string relativePath) => new Uri(_baseUri, relativePath);

        // Helper: set/clear bearer token used by the shared client
        public static void SetBearerToken(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                _client.DefaultRequestHeaders.Authorization = null;
            else
                _client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
        }
    }



}
