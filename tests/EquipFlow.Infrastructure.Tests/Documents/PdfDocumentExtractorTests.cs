using System.Globalization;
using System.Text;
using EquipFlow.Infrastructure.Documents.Extractors;

namespace EquipFlow.Infrastructure.Tests.Documents;

/// <summary>
/// A PDF draws words, not sentences. Where a word processor writes a space character between two
/// words, a design tool positions each word and writes no space at all, and the same document then
/// reads back as one long word. Both fixtures below hold the same two lines, one written each way,
/// and the extractor has to give the same text for both.
/// </summary>
public sealed class PdfDocumentExtractorTests
{
    private const string FirstLine = "P-101 Mechanical Seal Replacement";
    private const string SecondLine = "Line-1, 2026-12-14.";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExtractsWordsAndLinesWhicheverWayThePdfDrawsThem(bool wordsAreSeparatedBySpaceCharacters)
    {
        var path = WritePdf(wordsAreSeparatedBySpaceCharacters);
        try
        {
            var text = await ExtractFirstPageAsync(path);

            // The space between the words, which a positioned-word PDF does not contain.
            Assert.Contains(FirstLine, text, StringComparison.Ordinal);
            Assert.Contains(SecondLine, text, StringComparison.Ordinal);

            // The line break, which the chunker needs before it can see a section heading.
            Assert.Contains($"{FirstLine}\n{SecondLine}", text, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task GivesBothLayoutsTheSameText()
    {
        var byPosition = WritePdf(wordsAreSeparatedBySpaceCharacters: false);
        var bySpaceCharacter = WritePdf(wordsAreSeparatedBySpaceCharacters: true);
        try
        {
            Assert.Equal(
                await ExtractFirstPageAsync(bySpaceCharacter),
                await ExtractFirstPageAsync(byPosition));
        }
        finally
        {
            File.Delete(byPosition);
            File.Delete(bySpaceCharacter);
        }
    }

    [Fact]
    public async Task KeepsThePageNumberTheFileGives()
    {
        var path = WritePdf(wordsAreSeparatedBySpaceCharacters: false);
        try
        {
            await using var stream = File.OpenRead(path);
            var extracted = await new PdfDocumentExtractor()
                .ExtractAsync(stream, Path.GetFileName(path), CancellationToken.None);

            Assert.Equal(1, Assert.Single(extracted.Pages).PageNumber);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task<string> ExtractFirstPageAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        var extracted = await new PdfDocumentExtractor()
            .ExtractAsync(stream, Path.GetFileName(path), CancellationToken.None);

        return Assert.Single(extracted.Pages).Text;
    }

    /// <summary>
    /// Writes a one-page PDF holding <see cref="FirstLine"/> above <see cref="SecondLine"/>, either
    /// as one text run per line with the spaces as characters, or as one run per word at its own
    /// position with no space character anywhere.
    /// </summary>
    private static string WritePdf(bool wordsAreSeparatedBySpaceCharacters)
    {
        var content = new StringBuilder();
        if (wordsAreSeparatedBySpaceCharacters)
        {
            content.Append(TextRun(FirstLine, 72, 720)).Append('\n');
            content.Append(TextRun(SecondLine, 72, 700)).Append('\n');
        }
        else
        {
            AppendPositionedLine(content, FirstLine, 720);
            AppendPositionedLine(content, SecondLine, 700);
        }

        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
                + "/Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            string.Create(
                CultureInfo.InvariantCulture,
                $"<< /Length {content.Length + 1} >>\nstream\n{content}\nendstream"),
        };

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xrefAt = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        pdf.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xrefAt}\n%%EOF\n");

        var path = Path.Combine(Path.GetTempPath(), $"equipflow-{Guid.NewGuid():N}.pdf");
        File.WriteAllText(path, pdf.ToString(), Encoding.Latin1);
        return path;
    }

    private static void AppendPositionedLine(StringBuilder content, string line, int baseline)
    {
        // Helvetica at 12 point is about 6 points a character, and the 8 point gap between the runs
        // is what a design tool leaves between two words. No space character is written.
        var x = 72.0;
        foreach (var word in line.Split(' '))
        {
            content.Append(TextRun(word, x, baseline)).Append('\n');
            x += (word.Length * 6.0) + 8.0;
        }
    }

    private static string TextRun(string text, double x, int baseline) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"BT /F1 12 Tf {x:0.0} {baseline} Td ({text}) Tj ET");
}
