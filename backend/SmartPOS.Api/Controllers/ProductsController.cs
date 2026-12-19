using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ProductService service, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? search, [FromQuery] int? categoryId,
        [FromQuery] bool? active, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice,
        CancellationToken cancellationToken)
        => Ok(await service.SearchAsync(search, categoryId, active, minPrice, maxPrice, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await service.GetByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("barcode/{barcode}")]
    public async Task<IActionResult> GetByBarcode(string barcode, CancellationToken cancellationToken)
    {
        var product = await service.GetByBarcodeAsync(barcode, cancellationToken);
        return product is null ? NotFound(new { message = "Product not found" }) : Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.CreateAsync(request, cancellationToken);
        if (product is null)
            return BadRequest(new { message = "Invalid product or barcode already exists" });
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.UpdateAsync(id, request, cancellationToken);
        if (product is null)
            return BadRequest(new { message = "Invalid product, barcode already exists, or product not found" });
        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => await service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        var product = await service.GetByIdAsync(id, cancellationToken);
        if (product is null) return NotFound();
        var updated = await service.UpdateAsync(id, new UpdateProductRequest(product.Name, product.Barcode,
            product.Price, product.Stock, product.CategoryId, product.ImageUrl, false), cancellationToken);
        return updated is null ? BadRequest() : Ok(updated);
    }

    [HttpPost("{id:int}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, CancellationToken cancellationToken)
    {
        var product = await service.GetByIdAsync(id, cancellationToken);
        if (product is null) return NotFound();
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length == 0 || file.Length > 5 * 1024 * 1024 || !allowed.Contains(extension))
            return BadRequest(new { message = "Choose a JPG, PNG, GIF, or WEBP image up to 5 MB" });

        var directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "product-images");
        Directory.CreateDirectory(directory);
        var fileName = $"{id}-{Guid.NewGuid():N}{extension}";
        await using var stream = System.IO.File.Create(Path.Combine(directory, fileName));
        await file.CopyToAsync(stream, cancellationToken);

        var imageUrl = $"/product-images/{fileName}";
        var updated = await service.UpdateAsync(id, new UpdateProductRequest(product.Name, product.Barcode,
            product.Price, product.Stock, product.CategoryId, imageUrl, product.Active), cancellationToken);
        return updated is null ? BadRequest() : Ok(updated);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Import(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0 || !file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "A CSV file is required" });

        using var reader = new StreamReader(file.OpenReadStream());
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (headerLine is null) return BadRequest(new { message = "CSV file is empty" });
        var headers = ParseCsvLine(headerLine).Select(h => h.Trim().ToLowerInvariant()).ToList();
        int Column(string name) => headers.FindIndex(h => h == name);
        var nameColumn = Column("name");
        var barcodeColumn = Column("barcode");
        var priceColumn = Column("price");
        var stockColumn = Column("stock");
        if (nameColumn < 0 || barcodeColumn < 0 || priceColumn < 0 || stockColumn < 0)
            return BadRequest(new { message = "CSV headers must include name, barcode, price, and stock" });

        var imported = 0;
        var skipped = 0;
        var errors = new List<string>();
        var categoryColumn = Column("categoryid");
        var activeColumn = Column("active");
        string? line;
        var lineNumber = 1;
        while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = ParseCsvLine(line);
            string Field(int index) => index >= 0 && index < fields.Count ? fields[index].Trim() : string.Empty;
            if (!decimal.TryParse(Field(priceColumn), out var price) ||
                !int.TryParse(Field(stockColumn), out var stock) ||
                string.IsNullOrWhiteSpace(Field(nameColumn)) ||
                string.IsNullOrWhiteSpace(Field(barcodeColumn)))
            {
                skipped++; errors.Add($"Line {lineNumber}: invalid required value");
                continue;
            }

            int? categoryId = null;
            if (categoryColumn >= 0 && int.TryParse(Field(categoryColumn), out var parsedCategoryId))
                categoryId = parsedCategoryId;
            var active = true;
            if (activeColumn >= 0 && bool.TryParse(Field(activeColumn), out var parsedActive))
                active = parsedActive;

            var product = await service.CreateAsync(new CreateProductRequest(Field(nameColumn), Field(barcodeColumn),
                price, stock, categoryId, active), cancellationToken);
            if (product is null) { skipped++; errors.Add($"Line {lineNumber}: invalid product or duplicate barcode"); }
            else imported++;
        }
        return Ok(new { imported, skipped, errors });
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (character == ',' && !quoted)
            { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(character);
        }
        fields.Add(current.ToString());
        return fields;
    }
}
