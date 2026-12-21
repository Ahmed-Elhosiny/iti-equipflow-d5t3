using EquipFlow.Application.Ports;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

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
                pages.Add(new ExtractedPage(page.Number, ReadPageText(page)));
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

    /// <summary>
    /// Reads one page as lines of words.
    /// </summary>
    /// <remarks>
    /// <see cref="Page.Text"/> is every character in the order the content stream draws them, with
    /// nothing between them. A PDF that writes a space character between words reads correctly that
    /// way, but a PDF from a design tool or a word processor that positions each word instead of
    /// writing spaces comes back as one long word: a resume's heading arrived as
    /// "AhmedElhosiny+Cairo,Egypt". It also never produces a line break, and the chunker finds
    /// section headings by line.
    ///
    /// The words are all there with their own boxes, so the lines are rebuilt from those: words
    /// whose baselines sit within half a line height of each other belong to the same line, ordered
    /// left to right, and lines run top to bottom. That gives the same text for a PDF that writes
    /// spaces and for one that positions its words.
    /// </remarks>
    private static string ReadPageText(Page page)
    {
        var words = page.GetWords()
            .Where(word => !string.IsNullOrWhiteSpace(word.Text))
            .ToList();

        if (words.Count == 0)
        {
            return page.Text;
        }

        // A PDF's y axis runs upwards, so the first line of a page is the one with the largest
        // bottom. Reading down the page is then the reverse of that order.
        var ordered = words
            .OrderByDescending(word => word.BoundingBox.Bottom)
            .ThenBy(word => word.BoundingBox.Left)
            .ToList();

        var text = new System.Text.StringBuilder();
        var lineBottom = ordered[0].BoundingBox.Bottom;
        var lineHeight = ordered[0].BoundingBox.Height;

        foreach (var word in ordered)
        {
            var box = word.BoundingBox;
            var tolerance = Math.Max(1.0, Math.Max(lineHeight, box.Height) * 0.5);

            if (Math.Abs(box.Bottom - lineBottom) > tolerance)
            {
                text.Append('\n');
                lineBottom = box.Bottom;
                lineHeight = box.Height;
            }
            else if (text.Length > 0 && text[^1] != '\n')
            {
                text.Append(' ');
            }

            text.Append(word.Text);
        }

        return text.ToString();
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
