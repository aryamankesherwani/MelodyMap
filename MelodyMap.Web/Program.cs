using MelodyMap.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddMemoryCache(options =>
{
    // Cap cached playlist results so memory stays bounded instead of growing without limit.
    options.SizeLimit = 200;
});

// Load the hand-checked dataset once at startup so every request reuses it.
var datasetStore = DatasetStore.LoadFromAppDirectory(AppContext.BaseDirectory);
builder.Services.AddSingleton(datasetStore);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/NotFound", "?code={0}");

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
