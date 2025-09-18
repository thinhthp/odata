using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;
using OData.Data;
using OData.Models;
using OData.Helpers;

var builder = WebApplication.CreateBuilder(args);

// OData EDM model
var odataBuilder = new ODataConventionModelBuilder();
odataBuilder.EntitySet<Country>("Countries");
odataBuilder.EntitySet<Province>("Provinces");
odataBuilder.EntitySet<CaseRecord>("CaseRecords");
IEdmModel edmModel = odataBuilder.GetEdmModel();

// Controllers + OData
builder.Services
    .AddControllers()
    .AddOData(options => options.Select().Filter().OrderBy().Expand().Count()
        .SetMaxTop(null)
        .AddRouteComponents("odata", edmModel));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DB (PostgreSQL)
builder.Services.AddDbContext<CovidContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Import CSVs at startup (expects ./Data/*.csv)
var dataDir = Path.Combine(builder.Environment.ContentRootPath, "CovidData");
builder.Services.AddHostedService(provider => new DataImportHostedService(provider, dataDir));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();