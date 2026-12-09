using EventEaseApp.Components;
using EventEaseApp.Services;
using Microsoft.AspNetCore.Components.Server.Circuits;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Mock in-memory data store shared by all users (replace with a real data service later).
// TimeProvider instead of DateTime.Now keeps time-dependent code testable (swap in FakeTimeProvider).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<EventService>();

// Session state:
//  - UserSession is scoped = one per circuit (browser tab), persisted to encrypted sessionStorage.
//  - SessionTracker is app-wide; the circuit handler counts connected sessions.
builder.Services.AddScoped<UserSession>();
builder.Services.AddSingleton<SessionTracker>();
builder.Services.AddScoped<CircuitHandler, SessionTrackingCircuitHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
