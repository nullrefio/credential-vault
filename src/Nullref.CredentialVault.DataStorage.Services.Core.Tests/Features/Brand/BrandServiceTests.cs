using Nullref.CredentialVault.DataStorage.Services.Core.Features.Brand.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Brand;

public class BrandServiceTests : TestBase
{
    public BrandServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private BrandService Brands => new(serviceConfiguration);

    [Fact]
    public async Task Get_Staff_ListsBrandsByName()
    {
        context.Brand.Add(new DbEntity.Brand { Name = "Aardvark Staffing" });
        context.SaveChanges();

        var result = await Brands.Get();

        Assert.Equal(["Aardvark Staffing", "Test Brand"], result.Items.Select(x => x.Name));
    }

    [Fact]
    public async Task Get_Clinician_IsForbidden()
    {
        SignInAs(Clinician.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Brands.Get());
    }

    [Fact]
    public async Task Get_Anonymous_IsForbidden()
    {
        SignOut();

        await Assert.ThrowsAsync<ForbiddenException>(() => Brands.Get());
    }
}
