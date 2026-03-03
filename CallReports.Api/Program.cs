using CallReports.Api.Infrastructure;
using CallReports.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// HttpClient factory (servirà per Kalliope reale)
builder.Services.AddHttpClient();

// Session store (in memoria)
builder.Services.AddSingleton<ISessionStore, InMemorySessionStore>();

// Client Kalliope (stub per ora)
builder.Services.AddScoped<IKalliopeClient, KalliopeClient>();

// Estrazione chiamate (DEMO per ora)
builder.Services.AddScoped<ICallExtractionService, FakeCallExtractionService>();

// ✅ CORS: permette ad Angular (localhost:4200) di chiamare il backend in dev
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200", "https://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ CORS va prima di MapControllers
app.UseCors("AllowAngularDev");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();