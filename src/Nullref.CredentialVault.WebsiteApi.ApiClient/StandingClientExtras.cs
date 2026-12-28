using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Nullref.CredentialVault.WebsiteApi.ApiClient
{
    /// <summary>
    /// The calls a partner system (the job board) makes, with the awkward generated names tidied: <c>GetStandingAsync</c> and
    /// <c>GetBadgeSvgAsync</c>. A 404 means the vault holds no such clinician (or, for the badge, that the clinician is not Verified), so both
    /// return null: "no badge" is an answer, not an error. Send the partner key with <c>CredentialVaultClient.UseApiKey</c>.
    /// </summary>
    public partial class StandingClient
    {
        /// <summary>A clinician's standing by NPI (one word and counts, nothing identifying), or null when the vault does not hold that NPI.</summary>
        public async Task<StandingModel> GetStandingAsync(string npi, CancellationToken cancellationToken = default)
        {
            try
            {
                return await NpiAsync(npi, cancellationToken).ConfigureAwait(false);
            }
            catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        /// <summary>The "Verified by Credential Vault" badge as SVG text, or null when there is none. The generated method drops the body, so this reads it directly.</summary>
        public async Task<string> GetBadgeSvgAsync(string npi, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, BaseUrl.TrimEnd('/') + "/api/v1/standing/npi/" + Uri.EscapeDataString(npi) + "/badge.svg");
            ApplyTemplate(request);
            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
                throw new ApiException("The badge request failed.", (int)response.StatusCode, null, null, null);
            return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        }
    }
}
