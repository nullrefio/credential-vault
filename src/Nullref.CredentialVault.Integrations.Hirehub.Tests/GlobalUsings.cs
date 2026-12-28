global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Logging.Abstractions;
global using Moq;
global using Nullref.EFCore.Extensions;
global using Nullref.HireHub.IntegrationApi.ApiClient;
global using Nullref.CredentialVault.DataStorage;
global using Nullref.CredentialVault.Domain.Types;
global using Nullref.CredentialVault.Infrastructure;
global using Nullref.CredentialVault.Integrations.Hirehub.Models;
global using Nullref.CredentialVault.Integrations.Hirehub.Services;
global using Nullref.CredentialVault.Integrations.Hirehub.Utilities;
global using Xunit;
global using DbEntity = Nullref.CredentialVault.DataStorage.Entity;

[assembly: System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
