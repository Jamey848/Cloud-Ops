using CloudOpsBlazor.Components;
using CloudOpsBlazor.Services;
using Supabase;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace CloudOpsBlazor
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            builder.Services.AddScoped(sp => new HttpClient
            {
                BaseAddress = new Uri(
                builder.Configuration["ApiBaseUrl"]
                ?? "https://localhost:7030/")
            });

            builder.Services.AddScoped<ProtectedSessionStorage>();

            builder.Services.AddScoped(provider =>
            {
                var configuration = provider.GetRequiredService<IConfiguration>();

                var url = configuration["Supabase:Url"]!;
                var key = configuration["Supabase:Key"]!;

                return new Supabase.Client(url, key);
            });

            builder.Services.AddScoped<AuthService>();

            builder.Services.AddHttpClient();

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseStatusCodePagesWithReExecute("/not-found");

            app.UseAntiforgery();

            app.MapStaticAssets();

            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            app.Run();

        }
    }
}
