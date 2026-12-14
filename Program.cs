using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TsukidenFinancePortal.Data;
using TsukidenFinancePortal.Forms;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal;

static class Program
{
    public static IServiceProvider Services = null!;

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var cfg = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json").Build();
        var sc = new ServiceCollection();
        sc.AddSingleton<IConfiguration>(cfg);
        sc.AddDbContextFactory<PortalDbContext>(o => o.UseSqlServer(cfg.GetConnectionString("DefaultConnection")));
        sc.AddSingleton(cfg.GetSection("Portal").Get<PortalOptions>() ?? new PortalOptions());
        sc.AddSingleton<Session>();
        sc.AddSingleton<AuthService>();
        sc.AddSingleton<ResourceService>();
        sc.AddTransient<HanaQueryService>();
        Services = sc.BuildServiceProvider();

        try
        {
            using var db = Services.GetRequiredService<IDbContextFactory<PortalDbContext>>().CreateDbContext();
            PortalDbContext.SeedAsync(db).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Cannot connect to SQL Server. Check appsettings.json.\n\n" + ex.Message, "Tsukiden Portal", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var auth = Services.GetRequiredService<AuthService>();
        var session = Services.GetRequiredService<Session>();
        while (true)
        {
            using (var login = new LoginForm(auth)) { if (login.ShowDialog() != DialogResult.OK) return; }
            Form shell = session.IsAdmin ? new AdminForm(Services) : new EmployeeForm(Services);
            Application.Run(shell);          // returns on logout or close
            if (session.Current != null) return; // closed window without logout -> exit
        }
    }
}
