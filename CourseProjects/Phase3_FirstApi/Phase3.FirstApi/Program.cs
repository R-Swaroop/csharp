using Phase3.FirstApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Service Registration (DI Container) ────────────────────────────────────

// Registers controller services: routing, model binding, validation, JSON formatting.
builder.Services.AddControllers();

// Registers Swagger/OpenAPI services (Swashbuckle).
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Phase 3 Banking API", Version = "v1" });
});

// Register our application services.
// AddScoped → one instance per HTTP request (appropriate for business services).
builder.Services.AddScoped<ICustomerService, CustomerService>();

// ─── Build the Application ──────────────────────────────────────────────────
var app = builder.Build();

// ─── Middleware Pipeline Configuration ──────────────────────────────────────
// ORDER MATTERS! Middleware runs top to bottom on request, bottom to top on response.

if (app.Environment.IsDevelopment())
{
    // Expose OpenAPI JSON and Swagger UI only in development.
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Phase 3 Banking API v1");
        options.RoutePrefix = "swagger";
    });
}

// Redirect HTTP → HTTPS. Must be early in pipeline.
app.UseHttpsRedirection();

// Authorization middleware. Checks roles/policies for [Authorize] endpoints.
app.UseAuthorization();

// Map controller routes to endpoints.
app.MapControllers();

app.Run();
