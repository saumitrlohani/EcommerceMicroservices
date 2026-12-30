namespace ProductService.Exceptions;

public class DuplicateSkuException : Exception
{
    public DuplicateSkuException()
        : base("A product with this SKU already exists.")
    {
    }
}