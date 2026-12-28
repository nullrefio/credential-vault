using System;
using System.Collections.Generic;

namespace Nullref.CredentialVault.WebsiteApi.ApiClient
{
    /// <summary>
    /// Base of every generated client (the generator is configured with this class name). Holds the bearer token and any
    /// headers each request should carry. The per-client <c>PrepareRequest</c> partials that apply them are added after the
    /// first generation; see README.md.
    /// </summary>
    public abstract class ClientBase : IDisposable
    {
        private bool disposedValue;

        public System.Net.Http.Headers.AuthenticationHeaderValue TemplateAuthorization { get; set; } = null;
        public List<Tuple<string, string>> TemplateRequestHeaders { get; } = new List<Tuple<string, string>>();

        /// <summary>Puts the bearer token and the template headers on a request. Called by each client's generated <c>PrepareRequest</c>.</summary>
        protected void ApplyTemplate(System.Net.Http.HttpRequestMessage request)
        {
            if (TemplateAuthorization != null) request.Headers.Authorization = TemplateAuthorization;
            foreach (var header in TemplateRequestHeaders)
            {
                request.Headers.Remove(header.Item1);
                request.Headers.TryAddWithoutValidation(header.Item1, header.Item2);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            disposedValue = true;
        }

        void IDisposable.Dispose()
        {
            if (!disposedValue) Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
