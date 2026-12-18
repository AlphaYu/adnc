namespace Adnc.Modulith.Host.Controllers.Catalog;

[Route($"{RouteConsts.CatalogRoot}/products")]
[ApiController]
public class ProductController(ICatalogAppService catalogAppService) : AdncControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<IdDto>> CreateAsync([FromBody] ProductCreationDto input)
        => CreatedResult(await catalogAppService.CreateAsync(input));

    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ProductDto>> GetAsync([FromRoute] long id)
    {
        var product = await catalogAppService.GetAsync(id);
        return product is null ? NotFound() : product;
    }
}
