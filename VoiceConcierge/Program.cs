using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using VoiceConcierge.Data;
using VoiceConcierge.Interfaces;
using VoiceConcierge.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "VoiceConcierge API", Version = "v1" });
});

// EF Core DbContext registration (use appsettings connection string if present)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? "your-connection-string"));

// Register application services
builder.Services.AddScoped<FAQService>();

// Voice service selection: use Python-backed service when enabled in config, otherwise use built-in C# service.
var usePython = builder.Configuration.GetValue<bool>("VoiceConcierge:UsePython", false);
if (usePython)
{
    builder.Services.AddSingleton<IVoiceService, PythonVoiceService>();
}
else
{
    builder.Services.AddSingleton<IVoiceService, VoiceService>();
}

var app = builder.Build();

// Configure the HTTP request pipeline.
// Enable Swagger UI for local testing (remove or guard with env check for production)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "VoiceConcierge API v1");
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
