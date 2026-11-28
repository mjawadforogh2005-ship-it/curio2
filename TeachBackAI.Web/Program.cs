using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using TeachBackAI.Web.Components;
using TeachBackAI.Web.Data;
using TeachBackAI.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDataProtection();
builder.Services.AddDbContext<ClassroomDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Classroom") ?? "Data Source=classroom.db"));
builder.Services.AddScoped<Classroom>();
builder.Services.AddScoped<Alex>();
builder.Services.AddSingleton<IGeneration>(GenerationProvider.Create);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("classroom", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ClassroomDb>().Database.Migrate();
app.UseExceptionHandler("/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAntiforgery();
var protector = app.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("TeachBack.Browser.v1");
app.Use(async (context, next) =>
{
    if (context.GetEndpoint() == null) { await next(); return; }
    Guid owner = Guid.Empty;
    if (context.Request.Cookies.TryGetValue("classroom", out var cookie))
        try { Guid.TryParse(protector.Unprotect(cookie), out owner); } catch (CryptographicException) { }
    var db = context.RequestServices.GetRequiredService<ClassroomDb>();
    if (owner == Guid.Empty || !await db.Students.AnyAsync(s => s.Id == owner))
    {
        if (!HttpMethods.IsGet(context.Request.Method)) { context.Response.StatusCode = 403; return; }
        owner = Guid.NewGuid();
        await context.RequestServices.GetRequiredService<Classroom>().CreateStudent(owner);
        context.Response.Cookies.Append("classroom", protector.Protect(owner.ToString()), new CookieOptions
        {
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(90)
        });
    }
    context.Items["owner"] = owner;
    context.Response.Headers.CacheControl = "private, no-store";
    await next();
});
app.MapPost("/classroom/{action}", async (string action, HttpContext c, Classroom classroom, IAntiforgery antiforgery) =>
{
    try { await antiforgery.ValidateRequestAsync(c); } catch (AntiforgeryValidationException) { return Results.BadRequest("Reload the page and try again."); }
    var form = await c.Request.ReadFormAsync();
    var owner = (Guid)c.Items["owner"]!;
    try
    {
        if (action == "start" && int.TryParse(form["topic"], out var topic))
        {
            var session = await classroom.Start(owner, topic, form["mode"] == "challenge", c.RequestAborted,
                form["persona"].ToString(), form["language"].ToString());
            return Results.Redirect($"/room/{session.Id}");
        }
        if (!Guid.TryParse(form["session"], out var id) || !int.TryParse(form["version"], out var version)) return Results.BadRequest();
        var current = await classroom.Load(owner, id);
        if (current == null) return Results.NotFound();
        try { await classroom.Update(current, version, action, form["explanation"].ToString(), c.RequestAborted); }
        catch (AnswerLanguageException) { return Results.Redirect($"/room/{id}?retry=language#latest"); }
        return Results.Redirect(current.CompletedAt.HasValue ? $"/results/{id}" : $"/room/{id}#latest");
    }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Another tab updated this session. Reload the room."); }
    catch (InvalidOperationException ex) when (ex.GetType() == typeof(InvalidOperationException)) { return Results.BadRequest(ex.Message); }
}).RequireRateLimiting("classroom");
app.MapRazorComponents<App>();
app.Run();
