using Apps.Akeneo.Extensions;
using Apps.Akeneo.Helper.Polling;
using Apps.Akeneo.Invocables;
using Apps.Akeneo.Models.Request;
using Apps.Akeneo.Models.Request.Content;
using Apps.Akeneo.Models.Response.Content;
using Apps.Akeneo.Polling.Models.Memory;
using Apps.Akeneo.Polling.Models.Request;
using Apps.Akeneo.Services.Content;
using Blackbird.Applications.Sdk.Common.Invocation;
using Blackbird.Applications.Sdk.Common.Polling;
using Blackbird.Applications.SDK.Blueprints;
using Blackbird.Applications.Sdk.Common;

namespace Apps.Akeneo.Polling;

[PollingEventList("Content")]
public class ContentPollingList(InvocationContext invocationContext) : AkeneoInvocable(invocationContext)
{
    private readonly ContentServiceFactory _factory = new(invocationContext, null!);

    [MultipleEvents, BlueprintEventDefinition(BlueprintEvent.ContentCreatedOrUpdated)]
    [PollingEvent("On content created or updated", 
        "This event triggers whenever a content of an existing item is updated or a new item with content is created")]
    public async Task<PollingEventResponse<HashMemory, List<GetContentResponse>>> OnContentCreatedOrUpdated(
        PollingEventRequest<HashMemory> input,
        [PollingEventParameter] ContentTypesRequest contentTypesInput,
        [PollingEventParameter] ContentFilter filter,
        [PollingEventParameter] LocaleRequest localeInput)
    {
        if (input.Memory is null)
            return new() { FlyBird = false, Memory = new() { LastInteractionDate = DateTime.UtcNow } };
        
        var pollStartedAt = DateTime.UtcNow;
        
        contentTypesInput.ApplyDefaultValues();
        var services = _factory.GetContentServices(contentTypesInput.ContentTypes!);

        var searchInput = new SearchContentRequest
        {
            UpdatedAfter = input.Memory.LastInteractionDate,
            NameContains = filter.NameContains,
        };
        
        var results = await services.ExecuteMany(searchInput, localeInput);
        var batch = results.TakeChangedEntities(input.Memory, localeInput.Locale, pollStartedAt);

        return new()
        {
            FlyBird = batch.Count > 0,
            Result = batch.CastToEntities(localeInput.Locale).ToList(),
            Memory = input.Memory
        };
    }
    
    [MultipleEvents, PollingEvent("On content created", "This event triggers whenever new content is created")]
    public async Task<PollingEventResponse<DateAndProcessedIdsMemory, List<GetContentResponse>>> OnContentCreated(
        PollingEventRequest<DateAndProcessedIdsMemory> input,
        [PollingEventParameter] ContentTypesRequest contentTypesInput)
    {
        if (input.Memory is null)
            return new() { FlyBird = false, Memory = new() { LastInteractionDate = DateTime.UtcNow } };
    
        contentTypesInput.ApplyDefaultValues();
        var services = _factory.GetContentServices(contentTypesInput.ContentTypes!);
        
        // Akeneo has no ">=". Step back a second to get items sharing the saved timestamp
        var searchInput = new SearchContentRequest { CreatedAfter = input.Memory.LastInteractionDate.AddSeconds(-1) };
        var results = await services.ExecuteMany(searchInput, new LocaleRequest());
        
        var (batch, memory) = results.TakeNextBatch(input.Memory, x => x.Created, x => x.Id);

        return new()
        {
            FlyBird = batch.Count > 0,
            Result = batch.CastToEntities(string.Empty).ToList(),
            Memory = memory
        };
    }
}
