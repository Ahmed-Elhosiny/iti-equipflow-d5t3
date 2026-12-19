namespace EquipFlow.Application.Options;

/// <summary>
/// Configuration options for Ollama language model generation.
/// </summary>
/// <param name="BaseUrl">The base URL of the Ollama server.</param>
/// <param name="Model">The model identifier used for generation.</param>
/// <param name="EmbeddingModel">The model identifier used for embeddings.</param>
public sealed class OllamaOptions
{
    public string BaseUrl { get; init; } = "http://localhost:11434";
    public string Model { get; init; } = "qwen2.5:7b-instruct";
    public string EmbeddingModel { get; init; } = "mxbai-embed-large";

    /// <summary>
    /// The context window sent to Ollama as <c>num_ctx</c>. Ollama otherwise uses its own default,
    /// which is smaller than a grounded answer needs: the worst case here is 10000 characters of
    /// named-document sections plus the remaining passages, about 3300 input tokens, and 1200
    /// output tokens on top of it, so a 2048 window would silently cut either the passages or the
    /// answer. 8192 leaves room for the retry at double the output budget as well.
    /// </summary>
    public int ContextWindow { get; init; } = 8192;
}