namespace EquipFlow.Application.Ports;

/// <summary>
/// One page of an extracted document, and the page number it is cited as.
/// </summary>
/// <param name="PageNumber">The page number the file itself gives, or null when the format has no pages.</param>
/// <param name="Text">The text on that page, with its line breaks intact.</param>
public sealed record ExtractedPage(int? PageNumber, string Text);

/// <summary>
/// The text an extractor recovered from an uploaded file, kept page by page.
/// </summary>
/// <remarks>
/// The pages are kept rather than flattened into one string because two things downstream need
/// them: the chunker needs the line breaks to find section headings at all, and a citation needs the
/// page a chunk came from. A format with no pages (DOCX) is one page whose number is null, which is
/// the honest answer rather than a page number nobody supplied.
/// </remarks>
public sealed class ExtractedDocument
{
    private const string PageSeparator = "\n\n";

    /// <summary>
    /// Initializes a new instance of the <see cref="ExtractedDocument"/> class.
    /// </summary>
    /// <param name="pages">The pages, in file order.</param>
    public ExtractedDocument(IReadOnlyList<ExtractedPage> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        Pages = pages;
        Text = string.Join(PageSeparator, pages.Select(page => page.Text));
    }

    /// <summary>Gets the pages, in file order.</summary>
    public IReadOnlyList<ExtractedPage> Pages { get; }

    /// <summary>Gets the whole document text, pages separated by a blank line.</summary>
    public string Text { get; }

    /// <summary>
    /// Wraps plain text that has no page information, which is what a format without pages gives.
    /// </summary>
    /// <param name="text">The document text.</param>
    /// <returns>One page holding the text, with no page number.</returns>
    public static ExtractedDocument FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new ExtractedDocument([new ExtractedPage(null, text)]);
    }

    /// <summary>
    /// The page number that covers a character offset in <see cref="Text"/>.
    /// </summary>
    /// <param name="offset">An offset into <see cref="Text"/>.</param>
    /// <returns>The page's own number, or null when the document has no page numbers.</returns>
    public int? PageNumberAt(int offset)
    {
        var start = 0;
        foreach (var page in Pages)
        {
            var end = start + page.Text.Length;
            if (offset <= end)
            {
                return page.PageNumber;
            }

            start = end + PageSeparator.Length;
        }

        return Pages.Count == 0 ? null : Pages[^1].PageNumber;
    }
}
