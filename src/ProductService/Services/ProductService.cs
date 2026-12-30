
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProductService.Data;
using ProductService.DTOs;
using ProductService.Interfaces;
using ProductService.Models;
using ProductService.Exceptions;

namespace ProductService.Services;

public class ProductService : IProductService
{
    private readonly ProductDbContext _context;

    public ProductService(ProductDbContext context)
    {
        _context = context;
    }

    // GET: All products
    /*     public async Task<IEnumerable<ProductResponse>> GetAllProductsAsync()
        {
            var products = await _context.Products
                .AsNoTracking()
                .ToListAsync();

            return products.Select(MapToResponse).ToList();
        } */


    public async Task<PagedResponse<ProductResponse>> GetAllProductsAsync(ProductQueryParameters parameters)
    {
        IQueryable<Product> query = _context.Products.AsNoTracking();
        // 1. Apply category filter
        if (!string.IsNullOrWhiteSpace(parameters.Category))
        {
            query = query.Where(p =>p.Category == parameters.Category);
        }
        // 2. Apply minimum price filter
        if (parameters.MinPrice.HasValue)
        {
            query = query.Where(p =>p.Price >= parameters.MinPrice.Value);
        }
        // 3. Apply maximum price filter
        if (parameters.MaxPrice.HasValue)
        {
            query = query.Where(p =>p.Price <= parameters.MaxPrice.Value);
        }
        // 4. Get total records before pagination
        var totalRecords = await query.CountAsync();
        // 5. Apply sorting
        query = parameters.SortBy.ToLower() switch
        {
            "price" => parameters.SortOrder.ToLower() == "desc"
                ? query.OrderByDescending(p => p.Price).ThenBy(p => p.Id)
                : query.OrderBy(p => p.Price).ThenBy(p => p.Id),

            "createdat" => parameters.SortOrder.ToLower() == "desc"
                ? query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
                : query.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id),

            _ => parameters.SortOrder.ToLower() == "desc"
                ? query.OrderByDescending(p => p.Name).ThenBy(p => p.Id)
                : query.OrderBy(p => p.Name).ThenBy(p => p.Id)
        };

        // 6. Apply pagination
        var products = await query
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync();

        // 7. Map entities to DTOs
        var productResponses = products.Select(MapToResponse).ToList();

        // 8. Return paginated response
        return new PagedResponse<ProductResponse>
        {
            Items = productResponses,
            PageNumber = parameters.PageNumber,
            PageSize = parameters.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)parameters.PageSize)
        };
    }


    // GET: Product by ID
    public async Task<ProductResponse?> GetProductByIdAsync(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        return product is null ? null : MapToResponse(product);
    }

    // POST: Create product
    public async Task<ProductResponse> CreateProductAsync(CreateProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            Category = request.Category,
            SKU = request.SKU
        };

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateSkuException(ex))
        {
            throw new DuplicateSkuException();
        }

        return MapToResponse(product);
    }

    // PUT: Update product
    public async Task<ProductResponse?> UpdateProductAsync(
        int id, UpdateProductRequest request)
    {
        var existingProduct = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (existingProduct is null)
        {
            return null;
        }

        existingProduct.Name = request.Name;
        existingProduct.Description = request.Description;
        existingProduct.Price = request.Price;
        existingProduct.StockQuantity = request.StockQuantity;
        existingProduct.Category = request.Category;
        existingProduct.SKU = request.SKU;
        existingProduct.IsActive = request.IsActive;
        existingProduct.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateSkuException(ex))
        {
            throw new DuplicateSkuException();
        }

        return MapToResponse(existingProduct);
    }

    // DELETE: Delete product
    public async Task<bool> DeleteProductAsync(int id)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return false;
        }

        _context.Products.Remove(product);

        await _context.SaveChangesAsync();

        return true;
    }

    // Maps Product entity to ProductResponse DTO
    private static ProductResponse MapToResponse(Product product)
    {
        return new ProductResponse
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            Category = product.Category,
            SKU = product.SKU,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }
    private static bool IsDuplicateSkuException(DbUpdateException exception)
    {
        Console.WriteLine("Checking duplicate SKU exception...");

        Console.WriteLine(
            $"Inner exception type: {exception.InnerException?.GetType().FullName}");

        if (exception.InnerException is SqlException sqlException)
        {
            Console.WriteLine($"SQL Error Number: {sqlException.Number}");
            Console.WriteLine($"SQL Error Message: {sqlException.Message}");

            var isDuplicate =
                (sqlException.Number == 2601 || sqlException.Number == 2627)
                && sqlException.Message.Contains(
                    "IX_Products_SKU",
                    StringComparison.OrdinalIgnoreCase);

            //Console.WriteLine($"Is duplicate SKU: {isDuplicate}");

            return isDuplicate;
        }

        return false;
    }
}
