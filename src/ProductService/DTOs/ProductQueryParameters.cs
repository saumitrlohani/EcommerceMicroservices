
using System.ComponentModel.DataAnnotations;

namespace ProductService.DTOs;

public class ProductQueryParameters : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    public string? Category { get; set; }

    [Range(typeof(decimal), "0", "999999999.99")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "999999999.99")]
    public decimal? MaxPrice { get; set; }

    public string SortBy { get; set; } = "name";

    public string SortOrder { get; set; } = "asc";


    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (MinPrice.HasValue &&
            MaxPrice.HasValue &&
            MinPrice.Value > MaxPrice.Value)
        {
            yield return new ValidationResult(
                "Minimum price cannot be greater than maximum price.",
                [nameof(MinPrice), nameof(MaxPrice)]);
        }

        var allowedSortFields = new[] { "name", "price", "createdat" };

        if (!allowedSortFields.Contains(
            SortBy,
            StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "SortBy must be name, price, or createdAt.",
                [nameof(SortBy)]);
        }

        if (!string.Equals(SortOrder, "asc", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(SortOrder, "desc", StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "SortOrder must be either asc or desc.",
                [nameof(SortOrder)]);
        }
    }

}
