using PharmacyApp.Models;
using PharmacyApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Register the JSON-file-backed repositories as singletons so every request
// shares the same in-memory lock and reads/writes the same file on disk.
var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "Data");
builder.Services.AddSingleton(new JsonFileRepository<Medicine>(Path.Combine(dataDirectory, "medicines.json")));
builder.Services.AddSingleton(new JsonFileRepository<SaleRecord>(Path.Combine(dataDirectory, "sales.json")));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors("AllowAll");
app.UseDefaultFiles();   // serves wwwroot/index.html on "/"
app.UseStaticFiles();    // serves the SPA (html/css/js)

app.UseAuthorization();

app.MapControllers();

app.Run();
