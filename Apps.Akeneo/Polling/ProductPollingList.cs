using Apps.Akeneo.Helper.Polling;
using Apps.Akeneo.Invocables;
using Apps.Akeneo.Models.Entities;
using Apps.Akeneo.Models.Queries;
using Apps.Akeneo.Models.Request;
using Apps.Akeneo.Polling.Models.Memory;
using Apps.Akeneo.Polling.Models.Request;
using Blackbird.Applications.Sdk.Common;
using Blackbird.Applications.Sdk.Common.Invocation;
using Blackbird.Applications.Sdk.Common.Polling;
using RestSharp;

namespace Apps.Akeneo.Polling;

[PollingEventList("Products")]
public class ProductPollingList(InvocationContext invocationContext) : AkeneoInvocable(invocationContext)
{
    [MultipleEvents, PollingEvent("On product content created or updated", 
        "This event triggers whenever an existing product content is updated or a new product with content is created")]
    public async Task<PollingEventResponse<HashMemory, List<ProductEntity>>> OnProductsCreatedOrUpdated(
        PollingEventRequest<HashMemory> input, 
        [PollingEventParameter] ProductFilter filter,
        [PollingEventParameter] LocaleRequest localeInput)
    {
        if (input.Memory is null)
            return new() { FlyBird = false, Memory = new() { LastInteractionDate = DateTime.UtcNow } };

        var pollStartedAt = DateTime.UtcNow;

        var query = new SearchQuery();
        query.AddDateAfter("updated", input.Memory.LastInteractionDate);

        if (filter.Categories != null && filter.Categories.Any())
            query.Add("categories", new QueryOperator { Operator = "IN", Value = filter.Categories });

        if (filter.Enabled.HasValue)
            query.Add("enabled", new QueryOperator { Operator = "=", Value = filter.Enabled });

        var request = new RestRequest("products-uuid");
        request.AddQueryParameter("search", query.ToString());
        request.AddQueryParameter("locales", localeInput.Locale);

        var products = await Client.Paginate<ProductContentEntity>(request);
        var batch = products.TakeChangedEntities(input.Memory, localeInput.Locale, pollStartedAt);
        
        return new()
        {
            FlyBird = batch.Count > 0,
            Result = batch.Cast<ProductEntity>().ToList(),
            Memory = input.Memory
        };
    }
}
