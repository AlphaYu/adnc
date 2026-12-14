namespace Adnc.Modulith.Host.Controllers.Customer;

[Route($"{RouteConsts.CustomerRoot}/customers")]
[ApiController]
public class CustomerController(ICustomerAppService customerAppService) : AdncControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<ActionResult<IdDto>> CreateAsync([FromBody] CustomerCreationDto input)
        => CreatedResult(await customerAppService.CreateAsync(input));

    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<CustomerDto>> GetAsync([FromRoute] long id)
    {
        var customer = await customerAppService.GetAsync(id);
        return customer is null ? NotFound() : customer;
    }

    [AllowAnonymous]
    [HttpPut("{id:long}/recharge")]
    public async Task<ActionResult<IdDto>> RechargeAsync([FromRoute] long id, [FromBody] CustomerRechargeDto input)
        => Result(await customerAppService.RechargeAsync(id, input));
}
