namespace Nullref.CredentialVault.Infrastructure;

public class DocumentStoreSettings
{
    /// <summary>Folder that holds uploaded files. Relative paths are resolved against the app base directory.</summary>
    public string RootPath { get; set; } = "documents";
}
