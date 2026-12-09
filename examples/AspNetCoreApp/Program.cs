using Varify;
using Varify.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
// Untracked; points the example at a local laravel-spark, see the README.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

builder.Services.AddRazorPages();
builder.Services.Configure<VarifyOptions>(builder.Configuration.GetSection("Varify"));
builder.Services.Configure<VarifyCookieOptions>(builder.Configuration.GetSection("Varify:Cookie"));
builder.Services.AddVarify();

var app = builder.Build();
app.UseVarify();
app.MapRazorPages();
app.Run();
