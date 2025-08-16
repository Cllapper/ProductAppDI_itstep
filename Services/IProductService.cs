public interface IProductService
{
    Task<IEnumerable<Product>> GetAllProductsAsync();
    Task<Product?> GetProductByIdAsync(int id);
    Task CreateProductAsync(Product product, IFormFile? imageFile);
    Task UpdateProductAsync(Product product);
    Task DeleteProductAsync(int id);
}
