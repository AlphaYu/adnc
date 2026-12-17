using System.Text;
using Adnc.Demo.Cust.Api.Application.Contracts.Dtos.Customer;
using Adnc.Demo.Cust.Api.Repository.Extensions;
using Adnc.Demo.Remote.Event;
using Adnc.Demo.Remote.Http.Services;

namespace Adnc.Demo.Cust.Api.Application.Services;

/// <summary>
/// Customer management service
/// </summary>
public class CustomerAppService(IEfRepository<Customer> customerRepo, IEfRepository<TransactionLog> transactionLogRepo, IEventPublisher eventPublisher, IAdminRestClient adminRestClient)
    : AbstractAppService, ICustomerService
{
    public async Task<ServiceResult<IdDto>> CreateAsync(CustomerCreationDto input)
    {
        input.TrimStringFields();
        var exists = await customerRepo.AnyAsync(t => t.Account == input.Account);
        if (exists)
        {
            return Problem(HttpStatusCode.Forbidden, "The customer account already exists");
        }

        var customer = Mapper.Map<Customer>(input, IdGenerater.GetNextId());
        //customer.Password = InfraHelper.Encrypt.Md5(customer.Password);

        customer.FinanceInfo = new Finance()
        {
            Account = customer.Account,
            Balance = 0,
            Id = customer.Id
        };

        await customerRepo.InsertAsync(customer);
        return new IdDto(customer.Id);
    }

    public async Task<ServiceResult<IdDto>> RechargeAsync(long id, decimal balance)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == id);
        if (customer is null)
        {
            return Problem(HttpStatusCode.NotFound, "The customer account does not exist");
        }

        var transactionLog = new TransactionLog()
        {
            Id = IdGenerater.GetNextId(),
            CustomerId = customer.Id,
            Account = customer.Account,
            ExchangeType = ExchangeBehavior.Recharge,
            Remark = "",
            Amount = balance,
            ExchageStatus = ExchageStatus.Processing
        };
        await transactionLogRepo.InsertAsync(transactionLog);

        // Publish the recharge event
        var customerRechargedEvent = new CustomerRechargedEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(RechargeAsync),
            CustomerId = transactionLog.CustomerId,
            TransactionLogId = transactionLog.Id,
            Amount = transactionLog.Amount
        };
        await eventPublisher.PublishAsync(customerRechargedEvent);

        return new IdDto(transactionLog.Id);
    }

    public async Task<PageModelDto<CustomerDto>> GetPagedAsync(SearchPagedDto input)
    {
        input.TrimStringFields();
        var createTime = input.CreateTime;
        var whereCondition = ExpressionCreator
                                            .New<Customer>()
                                            .AndIf(createTime is { Length: > 1 } && createTime[0].HasValue && createTime[1].HasValue, x => x.CreateTime >= createTime![0]!.Value && x.CreateTime <= createTime[1]!.Value)
                                            .AndIf(input.Keywords.IsNotNullOrEmpty(), x => x.Account == input.Keywords);

        var count = await customerRepo.CountAsync(whereCondition);
        if (count == 0)
        {
            return new PageModelDto<CustomerDto>(input);
        }

        var customerDtos = await customerRepo
                                            .GetQueryable()
                                            .Where(whereCondition)
                                            .Select(x => new CustomerDto
                                            {
                                                Id = x.Id,
                                                Account = x.Account,
                                                Nickname = x.Nickname,
                                                Realname = x.Realname,
                                                CreateBy = x.CreateBy,
                                                CreateTime = x.CreateTime,
                                                Balance = x.FinanceInfo.Balance
                                            })
                                            .OrderByDescending(x => x.Id)
                                            .Skip(input.SkipRows())
                                            .Take(input.PageSize)
                                            .ToListAsync();

        return new PageModelDto<CustomerDto>(input, customerDtos, count);
    }

    public async Task<PageModelDto<CustomerDto>> GetPagedBySqlAsync(SearchPagedDto input)
    {
        input.TrimStringFields();
        var where = new StringBuilder(100)
                                    .AppendIf(!string.IsNullOrEmpty(input.Keywords), " AND account = @Keywords")
                                    .ToSqlWhereString();
        var orderBy = " ORDER BY id Desc";

        var queryCondition = new QueryCondition(where, orderBy, null, input);
        var queryResult = await customerRepo.GetPagedCustmersBySqlAsync<CustomerDto>(queryCondition, input.SkipRows(), input.PageSize);
        return new PageModelDto<CustomerDto>(input, queryResult.Content.ToArray(), queryResult.TotalCount);
    }

    public async Task<PageModelDto<TransactionLogDto>> GetTransactionLogsPagedAsync(SearchPagedDto input)
    {
        input.TrimStringFields();
        var createTime = input.CreateTime;
        var whereExpr = ExpressionCreator
                                            .New<TransactionLog>()
                                            .AndIf(createTime is { Length: > 1 } && createTime[0].HasValue && createTime[1].HasValue, x => x.CreateTime >= createTime![0]!.Value && x.CreateTime <= createTime[1]!.Value)
                                            .AndIf(input.Keywords.IsNotNullOrEmpty(), x => x.Account == input.Keywords);

        var count = await transactionLogRepo.CountAsync(whereExpr);
        if (count == 0)
        {
            return new PageModelDto<TransactionLogDto>(input);
        }

        var tranlogs = await transactionLogRepo
                                            .GetQueryable()
                                            .Where(whereExpr)
                                            .OrderByDescending(x => x.Id)
                                            .Skip(input.SkipRows())
                                            .Take(input.PageSize)
                                            .ToListAsync();

        var tranlogDtos = Mapper.Map<List<TransactionLogDto>>(tranlogs);

        var dictOptins = await adminRestClient.GetDictOptionsAsync("exchange_behavior,exchage_status");
        if (dictOptins is not null && dictOptins.Count > 0)
        {
            var behaviorOptions = dictOptins.FirstOrDefault(x => x.Code == "exchange_behavior")?.DictDataList ?? [];
            var statusOptions = dictOptins.FirstOrDefault(x => x.Code == "exchage_status")?.DictDataList ?? [];
            foreach (var tranlogDto in tranlogDtos)
            {
                var exchageStatus = tranlogDto.ExchageStatus.ToString();
                var exchangeType = tranlogDto.ExchangeType.ToString();
                tranlogDto.ExchangeTypeName = behaviorOptions.FirstOrDefault(x => x.Value == exchangeType)?.Label ?? string.Empty;
                tranlogDto.ExchageStatusName = statusOptions.FirstOrDefault(x => x.Value == exchageStatus)?.Label ?? string.Empty;
            }
        }
        return new PageModelDto<TransactionLogDto>(input, tranlogDtos, count);
    }
}
