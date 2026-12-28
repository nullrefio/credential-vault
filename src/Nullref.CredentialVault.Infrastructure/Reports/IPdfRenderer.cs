namespace Nullref.CredentialVault.Infrastructure.Reports;

/// <summary>Turns a <see cref="ReportDocument"/> into PDF bytes. The one place that knows which PDF library is used.</summary>
public interface IPdfRenderer
{
    byte[] Render(ReportDocument document);
}
