using TCG.Grpc;
using TCGLogicServer.Filters;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer;

internal class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.WebHost.UseUrls("http://localhost:5100");

        builder.Services.AddControllers(o => o.Filters.Add<GrpcExceptionFilter>());
        
        
        builder.Services.AddSingleton<DeckValidator>();

        // T3 address comes from appsettings.json
        var dataServer = new Uri(builder.Configuration["DataServer:Address"]
                                 ?? throw new InvalidOperationException("DataServer:Address is missing in appsettings.json"));

        // generated gRPC clients, one per service in Protos
        builder.Services.AddGrpcClient<CardService.CardServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<UserService.UserServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<DeckService.DeckServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<TournamentService.TournamentServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<TradeService.TradeServiceClient>(o => o.Address = dataServer);
        builder.Services.AddGrpcClient<MatchmakingService.MatchmakingServiceClient>(o => o.Address = dataServer);

        // our wrappers that map gRPC messages to TCG.Shared types
        builder.Services.AddScoped<CardCatalogGrpcClient>();
        builder.Services.AddScoped<TournamentGrpcClient>();
        builder.Services.AddScoped<TradeGrpcClient>();
        builder.Services.AddScoped<DeckGrpcClient>();
        builder.Services.AddScoped<UserGrpcClient>();
        builder.Services.AddScoped<MatchmakingGrpcClient>();

        var app = builder.Build();

        app.MapControllers();
        app.Run();
    }
}