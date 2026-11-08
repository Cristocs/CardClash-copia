namespace TCGLogicServer;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

internal class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.WebHost.UseUrls("http://localhost:5100");

        builder.Services.AddControllers();
        builder.Services.AddSingleton<DeckValidator>();
        builder.Services.AddSingleton<CardCatalogGrpcClient>();
        builder.Services.AddSingleton<CollectionGrpcClient>();
 
        var app = builder.Build();

        app.MapControllers();
        app.Run();
    }
}

    
    
