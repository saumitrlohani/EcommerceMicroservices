using ProductService.DTOs;
using ProductService.Models;

namespace ProductService.Interfaces;

public interface IProductService
{
    //Task<IEnumerable<ProductResponse>> GetAllProductsAsync();

    Task<PagedResponse<ProductResponse>> GetAllProductsAsync(ProductQueryParameters parameters);
    Task<ProductResponse?> GetProductByIdAsync(int id);

    Task<ProductResponse> CreateProductAsync(CreateProductRequest request);

    Task<ProductResponse?> UpdateProductAsync(int id, UpdateProductRequest request);

    Task<bool> DeleteProductAsync(int id);
}
