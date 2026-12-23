using Apps.Akeneo.Models.Entities;
using Apps.Akeneo.Polling.Models.Memory;

namespace Apps.Akeneo.Helper.Polling;

public static class PollingFilterHelper
{
    public static List<IContentEntity> TakeChangedEntities(
        this IEnumerable<IContentEntity> fetchedEntities,
        HashMemory memory,
        string targetLocale,
        DateTime pollStartedAt)
    {
        var batch = new List<IContentEntity>();
        bool hasMore = false;
        
        foreach (var entity in fetchedEntities.OrderBy(x => x.Updated))
        {
            string currentHash = ContentHashHelper.GenerateContentHash(entity.Values);

            if (IsChanged(entity, currentHash, memory) && HasDataForLocale(entity, targetLocale))
            {
                if (batch.Count == PollingBatchHelper.MaxBatchSize)
                {
                    // Don't save the hash so the entity still counts as changed on the next poll
                    hasMore = true;
                    continue;
                }
                
                batch.Add(entity);
            }
            
            memory.ContentHashes[entity.Id] = currentHash;
        }
        
        // Keep the date until everything is sent. This overlap catches items updated while the poll was running
        if (!hasMore)
            memory.LastInteractionDate = pollStartedAt.AddSeconds(-10);

        return batch;
    }

    private static bool IsChanged(IContentEntity entity, string currentHash, HashMemory memory)
    {
        return memory.ContentHashes.TryGetValue(entity.Id, out var previousHash)
            ? previousHash != currentHash
            : entity.Created.ToUniversalTime() >= memory.LastInteractionDate.ToUniversalTime();
    }
    
    private static bool HasDataForLocale(IContentEntity entity, string targetLocale)
    {
        if (entity.Values.Count == 0) 
            return false;

        return entity.Values.Values
            .SelectMany(valueArray => valueArray)
            .Any(productValue => string.Equals(productValue.Locale, targetLocale, StringComparison.OrdinalIgnoreCase));
    }
}