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
