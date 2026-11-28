using Microsoft.EntityFrameworkCore;
using IE3_P1.Data;
using IE3_P1.Repositories;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<SqliteDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IStudentsRepository, StudentsRepository>();
builder.Services.AddScoped<ICoursesRepository, CoursesRepository>();
builder.Services.AddScoped<ISubjectsRepository, SubjectsRepository>();
builder.Services.AddScoped<IEnrollmentsRepository, EnrollmentsRepository>();

// Allow hard-wired pages (http://localhost:8000) to call the API regardless of origin.
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        // Pages send/expect gender as "Male" / "Female" / "DoNotSpecify", not 0 / 1 / 2.
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve hard-wired static pages. app.UseStaticFiles() BEFORE app.UseHttpsRedirection() / app.MapControllers().
app.UseDefaultFiles();
app.UseStaticFiles();

var repoRootWwwroot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "wwwroot"));
if (Directory.Exists(repoRootWwwroot))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(repoRootWwwroot)
    });
}

// NOTE: HTTPS redirection is disabled on purpose. The pages call http://localhost:8000,
// and a redirect to https would break those fetch() calls.
// app.UseHttpsRedirection();

app.UseCors(); // hard-wired localhost:8000 pages can call API

app.UseAuthorization();

app.MapControllers();

// There is no index.html, so send "/" to the first page.
app.MapGet("/", () => Results.Redirect("/instructions.html"));

// Minimal API (not MVC): expose repository instruction markdown files for instructions.html.
app.MapGet("/api/instructions", (IWebHostEnvironment env) =>
{
    var instructionsDir = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "Instructions"));
    var files = new List<InstructionFile>();

    if (Directory.Exists(instructionsDir))
    {
        files = Directory.EnumerateFiles(instructionsDir, "*.md", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Select(path => new InstructionFile(Path.GetFileName(path)!, File.ReadAllText(path)))
            .ToList();
    }

    return Results.Ok(files);
});

app.Run();

record InstructionFile(string Name, string Content);