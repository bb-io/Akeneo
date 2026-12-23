namespace Apps.Akeneo.Polling.Models.Memory;

public class DateAndProcessedIdsMemory
{
    public DateTime LastInteractionDate { get; set; }
    public List<string> ProcessedIds { get; set; } = [];
}