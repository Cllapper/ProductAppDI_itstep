public class InMemoryProductService : IProductService
{
    private readonly List<Product> _products = new List<Product>
    {
        new Product { Id = 1, Name = "Ноутбук", Description = "Потужний ноутбук для роботи", Price = 35000 },
        new Product { Id = 2, Name = "Смартфон", Description = "Сучасний смартфон", Price = 20000 }
    };
    private int _nextId = 3;
    private readonly string _uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

    public InMemoryProductService()
    {
        if (!Directory.Exists(_uploadsFolder))
        {
            Directory.CreateDirectory(_uploadsFolder);
        }
    }

    public Task<IEnumerable<Product>> GetAllProductsAsync()
    {
        return Task.FromResult<IEnumerable<Product>>(_products);
    }

    public Task<Product?> GetProductByIdAsync(int id)
    {
        return Task.FromResult(_products.FirstOrDefault(p => p.Id == id));
    }

    public async Task CreateProductAsync(Product product, IFormFile? imageFile)
    {
        product.Id = _nextId++;
        if (imageFile != null && imageFile.Length > 0)
        {
            product.ImagePath = await SaveImageAsync(imageFile);
        }
        _products.Add(product);
    }

    public Task UpdateProductAsync(Product updatedProduct)
    {
        var product = _products.FirstOrDefault(p => p.Id == updatedProduct.Id);
        if (product != null)
        {
            product.Name = updatedProduct.Name;
            product.Description = updatedProduct.Description;
            product.Price = updatedProduct.Price;
        }
        return Task.CompletedTask;
    }

    public Task DeleteProductAsync(int id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product != null)
        {
             if(!string.IsNullOrEmpty(product.ImagePath))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", product.ImagePath.TrimStart('/'));
                if(File.Exists(filePath)) File.Delete(filePath);
            }
            _products.Remove(product);
        }
        return Task.CompletedTask;
    }

    private async Task<string> SaveImageAsync(IFormFile imageFile)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imageFile.FileName)}";
        var filePath = Path.Combine(_uploadsFolder, fileName);
        await using var stream = new FileStream(filePath, FileMode.Create);
        await imageFile.CopyToAsync(stream);
        return $"/uploads/{fileName}";
    }
}
