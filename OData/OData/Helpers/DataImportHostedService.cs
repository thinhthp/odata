using OData.Data;

namespace OData.Helpers
{
    public class DataImportHostedService : IHostedService
    {
        private readonly IServiceProvider _services;
        private readonly string _dataDir;

        public DataImportHostedService(IServiceProvider services, string dataDir)
        {
            _services = services;
            _dataDir = dataDir;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _services.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<CovidContext>();

            // ensure DB exists/migrated before import
            await ctx.Database.EnsureCreatedAsync(cancellationToken);

            var importer = new ImportCsvFiles(_dataDir);
            await importer.ImportAsync(ctx, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}