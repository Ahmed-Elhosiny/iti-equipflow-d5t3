using EquipFlow.Application.Ports;
using UglyToad.PdfPig;

namespace EquipFlow.Infrastructure.Documents.Extractors;

public sealed class PdfDocumentExtractor : IDocumentExtractor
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

            // CRITICAL FIX: CopyToAsync leaves the stream Position at the END.
            // We must reset it to 0 before attempting to read the magic bytes.
            documentStream.Position = 0;

            ValidatePdfSignature(documentStream, fileName);
            
            // Reset again to 0 so PdfPig can read the entire document from the beginning
            documentStream.Position = 0;

            using var pdfDocument = PdfDocument.Open(documentStream);

            // Page by page, because the page is what a citation promises and what the manager is
            // shown. Joining the pages into one string loses the only place the number exists.
            var pages = new List<ExtractedPage>();

            foreach (var page in pdfDocument.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                pages.Add(new ExtractedPage(page.Number, page.Text));
            }

            return new ExtractedDocument(pages);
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
            throw new InvalidDataException($"Unable to extract text from PDF '{fileName}'.", exception);
        }
    }

    private static void ValidatePdfSignature(Stream documentStream, string fileName)
    {
        Span<byte> signature = stackalloc byte[5];
        if (documentStream.Read(signature) != signature.Length ||
            !signature.SequenceEqual("%PDF-"u8))
        {
            throw new InvalidDataException($"The file '{fileName}' is not a valid PDF.");
        }
    }
}
