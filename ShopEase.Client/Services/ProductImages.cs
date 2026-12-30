namespace ShopEase.Client.Services;

public static class ProductImages
{
    public static string ForProduct(int productId)
    {
        return $"images/products/{productId}.jpg";
    }
}
