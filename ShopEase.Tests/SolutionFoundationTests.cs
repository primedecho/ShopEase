namespace ShopEase.Tests;

public class SolutionFoundationTests
{
    [Test]
    public void CoreAndSharedAssembliesAreReferenced()
    {
        Assert.That(typeof(ShopEase.Core.AssemblyMarker).Assembly.GetName().Name, Is.EqualTo("ShopEase.Core"));
        Assert.That(typeof(ShopEase.Shared.AssemblyMarker).Assembly.GetName().Name, Is.EqualTo("ShopEase.Shared"));
    }
}
