using DocumentFormat.OpenXml.Packaging;
using EquipFlow.Application.Ports;

namespace EquipFlow.Infrastructure.Documents.Extractors;

public sealed class DocxDocumentExtractor : IDocumentExtractor
{
    public async Task<ExtractedDocument> ExtractAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileStream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        try
        {
            using var documentStream = new MemoryStream();
            await fileStream.CopyToAsync(documentStream, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            ValidateDocxSignature(documentStream, fileName);
            documentStream.Position = 0;

            using var document = WordprocessingDocument.Open(documentStream, false);
            var text = document.MainDocumentPart?.Document?.Body?.InnerText ?? string.Empty;

            // A DOCX carries no page numbers; the pagination happens when Word lays it out. One page
            // with no number is the honest answer, and it is why a citation from a DOCX has no page
            // rather than a page that was never in the file.
            return new ExtractedDocument([new ExtractedPage(null, text)]);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new InvalidDataException($"Unable to extract text from DOCX '{fileName}'.", exception);
        }
    }

    private static void ValidateDocxSignature(Stream documentStream, string fileName)
    {
        Span<byte> signature = stackalloc byte[4];
        if (documentStream.Read(signature) != signature.Length ||
            signature[0] != 0x50 ||
            signature[1] != 0x4B ||
            signature[2] != 0x03 ||
            signature[3] != 0x04)
        {
            throw new InvalidDataException($"The file '{fileName}' is not a valid DOCX.");
        }
    }
}
