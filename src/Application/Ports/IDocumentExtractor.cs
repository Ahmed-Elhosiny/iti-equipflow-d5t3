namespace EquipFlow.Application.Ports;

public interface IDocumentExtractor
{
    Task<ExtractedDocument> ExtractAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken);
}
