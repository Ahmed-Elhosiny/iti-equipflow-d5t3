using EquipFlow.Application.Documents.Queries.Dtos;
using EquipFlow.Application.Ports;
using MediatR;

namespace EquipFlow.Application.Documents.Queries;

public sealed class GetDocumentsQueryHandler(IDocumentRepository repository)
    : IRequestHandler<GetDocumentsQuery, IReadOnlyList<DocumentDto>>
{
    public async Task<IReadOnlyList<DocumentDto>> Handle(
        GetDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        var documents = await repository.GetAllAsync(cancellationToken);

        // The equipment and line live on the chunks, so the list reads them in one projection
        // rather than showing a dash for every row.
        var placements = await repository.GetPlacementsAsync(
            documents.Select(document => document.Id).ToList(),
            cancellationToken);
        var byDocument = placements.ToDictionary(placement => placement.DocumentId);

        return documents.Select(document =>
        {
            byDocument.TryGetValue(document.Id, out var placement);

            return new DocumentDto(
                document.Id,
                document.Title,
                document.Type.ToString(),
                document.Status.ToString(),
                document.Metadata.Source,
                document.Metadata.Section,
                document.Metadata.Version,
                document.Metadata.Format,
                document.CreatedAt,
                placement?.Equipment,
                placement?.ProductionLine);
        }).ToList();
    }
}
