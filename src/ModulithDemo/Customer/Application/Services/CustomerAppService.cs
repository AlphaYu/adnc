namespace Adnc.Modulith.Customer.Application.Services;

public class CustomerAppService(IEfRepository<Repository.Entities.Customer> customerRepo, IEfRepository<TransactionLog> transactionLogRepo)
    : AbstractAppService, ICustomerAppService, ICustomerReadService
{
    public async Task<ServiceResult<IdDto>> CreateAsync(CustomerCreationDto input)
    {
        var exists = await customerRepo.AnyAsync(x => x.Account == input.Account);
        if (exists)
        {
            return Problem(HttpStatusCode.Conflict, "The customer account already exists.");
        }

        var customer = new Repository.Entities.Customer
        {
            Id = IdGenerater.GetNextId(),
            Account = input.Account,
            Nickname = input.Nickname,
            Balance = 0
        };

        await customerRepo.InsertAsync(customer);
        return new IdDto(customer.Id);
    }

    public async Task<CustomerDto?> GetAsync(long id)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == id);
        return customer is null ? null : Mapper.Map<CustomerDto>(customer);
    }

    public async Task<ServiceResult<IdDto>> RechargeAsync(long id, CustomerRechargeDto input)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == id, noTracking: false);
        if (customer is null)
        {
            return Problem(HttpStatusCode.NotFound, "The customer does not exist.");
        }

        customer.Balance += input.Amount;
        await customerRepo.UpdateAsync(customer);

        var transactionLog = new TransactionLog
        {
            Id = IdGenerater.GetNextId(),
            CustomerId = id,
            Account = customer.Account,
            ExchangeType = ExchangeBehavior.Recharge,
            ExchageStatus = ExchageStatus.Finished,
            ChangingAmount = customer.Balance - input.Amount,
            Amount = input.Amount,
            ChangedAmount = customer.Balance,
            Remark = "modulith recharge"
        };
        await transactionLogRepo.InsertAsync(transactionLog);
        return new IdDto(transactionLog.Id);
    }
}
