namespace Adnc.Modulith.Host.Controllers.Ordering;

[Route($"{RouteConsts.OrderingRoot}/orders")]
[ApiController]
public class OrderController(IOrderingAppService orderingAppService) : AdncControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<IdDto>> CreateAsync([FromBody] OrderCreationDto input)
        => CreatedResult(await orderingAppService.CreateAsync(input));

    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<OrderDto>> GetAsync([FromRoute] long id)
    {
        var order = await orderingAppService.GetAsync(id);
        return order is null ? NotFound() : order;
    }

    [AllowAnonymous]
    [HttpPost("{id:long}/retry-compensations")]
    public async Task<ActionResult<IdDto>> RetryCompensationsAsync([FromRoute] long id)
        => CreatedResult(await orderingAppService.RetryCompensationsAsync(id));
}
