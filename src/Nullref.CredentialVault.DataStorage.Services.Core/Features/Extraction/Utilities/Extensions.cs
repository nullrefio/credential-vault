using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Utilities;

public static class Extensions
{
    private static ExtractionFieldModel? F(DbEntity.ExtractionValue? v) => v is null ? null : new ExtractionFieldModel { Value = v.Value, Confidence = v.Confidence };

    public static ExtractionModel ToModel(this DbEntity.DocumentExtraction x) => new()
    {
        CredentialDocumentId = x.CredentialDocumentId, Status = x.Status, Extractor = x.Extractor, Error = x.Error,
        Type = Enum.TryParse<CredentialTypeConstants>(x.Fields?.Type, out var type) ? type : null,
        SubType = F(x.Fields?.SubType), Number = F(x.Fields?.Number), IssuingState = F(x.Fields?.IssuingState), IssuingBody = F(x.Fields?.IssuingBody),
        IssueDate = F(x.Fields?.IssueDate), ExpiryDate = F(x.Fields?.ExpiryDate), HolderName = F(x.Fields?.HolderName), CredentialId = x.CredentialId,
    };
}
