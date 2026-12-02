using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace PPPredictor.VersionChecker
{
    class VersionChecker
    {
#pragma warning disable CS0414
        private static readonly string baseUrl = "https://mods.no1noob.net";
        private static readonly string pageUrl = "api/PPPredictorVersion_1_40";
#pragma warning disable CS0414

#pragma warning disable CS1998
        public static async Task<string> GetCurrentVersionAsync()
        {
#if (!DEBUG)
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Accept.Add(
                        new MediaTypeWithQualityHeaderValue("application/json"));
                    client.BaseAddress = new Uri(baseUrl);
                    using (var response = await client.GetAsync(pageUrl))
                    {
                        if (!response.IsSuccessStatusCode) return string.Empty;
                        string result = await response.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<VersionInfo>(result)?.NewestVersion ?? string.Empty;
                    }
                }
            }
            catch
            {
                return string.Empty;
            }
#else
            return "1.0.0";
#endif
        }
#pragma warning restore CS1998
    }
}
