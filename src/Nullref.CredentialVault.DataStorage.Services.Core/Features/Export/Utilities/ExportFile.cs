namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;

/// <summary>A finished file ready to hand to the caller, with the SHA-256 that was written to the export log.</summary>
public sealed record ExportFile(byte[] Bytes, string FileName, string ContentType, string Sha256);

/// <summary>What is being exported, for the log and the file name.</summary>
public sealed record ReportRequest(string Key, ReportFormatConstants Format, string FileBaseName, string? Parameters = null);
