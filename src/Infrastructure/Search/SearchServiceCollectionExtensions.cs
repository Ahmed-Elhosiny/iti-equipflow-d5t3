using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EquipFlow.Infrastructure.Search;

public static class SearchServiceCollectionExtensions
{
    public static IServiceCollection AddRagSearchInfrastructure(
        this IServiceCollection services)
    {
        services.AddScoped<ISearchPort, HybridSearchAdapter>();
        services.AddScoped<IVectorSearchPort, PgVectorSearchAdapter>();
        services.AddScoped<IKeywordSearchPort, PostgresKeywordSearchAdapter>();
        services.AddSingleton<ReciprocalRankFusionService>();
        services.AddScoped<IRerankerPort, NoOpReranker>();
        services.AddScoped<ICorpusTagLookup, CorpusTagLookup>();
        services.AddScoped<CorpusScopeGate>();

        // The refusal gate reads the registry as well as the corpus, so it can tell an unknown
        // machine apart from a registered one whose documents have not been uploaded yet.
        services.AddScoped<Application.Search.Ports.IMachineRegistry, MachineRegistryLookup>();
        services.AddScoped<ICorpusVocabularyLookup, CorpusVocabularyLookup>();
        services.AddScoped<CorpusVocabularyGate>();
        services.AddScoped<ICorpusDocumentCodeLookup, CorpusDocumentCodeLookup>();
        services.AddScoped<DocumentCodeResolver>();
        services.AddScoped<ICorpusDocumentTitleLookup, CorpusDocumentTitleLookup>();
        services.AddScoped<DocumentTitleResolver>();
        services.AddScoped<IDocumentSectionReader, DocumentSectionReader>();

        return services;
    }
}
