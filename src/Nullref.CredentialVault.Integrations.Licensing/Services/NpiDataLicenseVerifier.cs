using System.Security.Cryptography;
using System.Text;
using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.Integrations.NpiData.Services;

namespace Nullref.CredentialVault.Integrations.Licensing.Services;

/// <summary>
/// Checks a state license against the state-board data NpiData serves (TX and CA confirmed; any state NpiData adds later is
/// picked up here with no change). It can try a request only when NpiData already holds a board row for that state and
/// number <b>on this NPI's own NPPES record</b>, which is also what ties the license to this clinician: the board files carry
/// no names, so a number typed against the wrong person would find no row on their NPI. A number NpiData does not have is
/// "not in our data" and goes to a person, never to Failed.
/// </summary>
[ScopedLifetime]
public class NpiDataLicenseVerifier : ILicenseVerifier
{
    private readonly INpiDataGateway _npiData;
    private readonly Dictionary<string, NpiResult<NpiProviderRecord>> _records = [];

    public NpiDataLicenseVerifier(INpiDataGateway npiData)
    {
        _npiData = npiData.ThrowIfArgumentNull();
    }

    public VerificationSourceConstants Source => VerificationSourceConstants.NpiDataStateBoard;

    public int Order => 10;

    public async Task<bool> CanVerify(LicenseCheckRequest request)
        => request.Manual is null && await FindRow(request) is not null;

    public async Task<LicenseCheckResult> Verify(LicenseCheckRequest request)
    {
        var row = await FindRow(request);

        // Without a decisive current/not-current flag there is nothing automated to conclude.
        if (row is not { IsCurrent: not null })
            return LicenseCheckResult.NotHandled(Source);

        var raw = string.Join('|', row.StateCode, LicenseNumber.Normalize(row.Number), row.Board, row.LicenseType, row.Status,
            row.IsCurrent, row.ExpirationDate?.ToString("yyyy-MM-dd"), row.HasPublicDiscipline);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();

        var description = $"{row.Board ?? "State board"}: {row.LicenseType ?? "license"}, status {row.Status ?? "unknown"}"
            + (row.ExpirationDate is { } e ? $", expires {e:yyyy-MM-dd}" : string.Empty)
            + ". Matched through the license listed on this NPI's NPPES record; the board file carries no name.";

        // A public discipline flag is a finding for a person, whatever the status.
        if (row.HasPublicDiscipline == true)
            return Result(VerificationStatusConstants.Discrepancy,
                $"{description} The board reports public discipline: {row.DisciplineSummary ?? "no summary given"}.", hash, row.ExpirationDate);

        if (row.IsCurrent == false)
            return Result(VerificationStatusConstants.Failed, $"{description} The board does not show it as current.", hash, row.ExpirationDate);

        // A null discipline flag means the board's flag was unreadable; that is not "clean", and is said so.
        var caveat = row.HasPublicDiscipline is null ? " The board's discipline flag could not be read." : string.Empty;
        return Result(VerificationStatusConstants.Verified, description + caveat, hash, row.ExpirationDate);
    }

    private LicenseCheckResult Result(VerificationStatusConstants status, string notes, string hash, DateTime? expiry)
        => new()
        {
            Handled = true,
            Source = Source,
            Status = status,
            Notes = notes,
            RawResponseHash = hash,
            ObservedExpiryDate = expiry,
        };

    private async Task<NpiStateLicense?> FindRow(LicenseCheckRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Npi) || string.IsNullOrWhiteSpace(request.StateCode) || string.IsNullOrWhiteSpace(request.Number))
            return null;

        if (!_records.TryGetValue(request.Npi, out var result))
            _records[request.Npi] = result = await _npiData.GetRecord(request.Npi);

        if (result is not { Succeeded: true, Value: { Found: true } record })
            return null;

        var number = LicenseNumber.Normalize(request.Number);
        return record.StateLicenses.FirstOrDefault(x =>
            x.Found
            && string.Equals(x.StateCode, request.StateCode, StringComparison.OrdinalIgnoreCase)
            && LicenseNumber.Normalize(x.Number) == number);
    }
}
