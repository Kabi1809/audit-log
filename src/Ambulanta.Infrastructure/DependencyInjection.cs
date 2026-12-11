using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Infrastructure.Audit;
using Ambulanta.Infrastructure.Identity;
using Ambulanta.Infrastructure.Persistence;
using Ambulanta.Infrastructure.Repositories;
using Ambulanta.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ambulanta.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AuditOptions>(config.GetSection(AuditOptions.Sekcija));
        var audit = config.GetSection(AuditOptions.Sekcija).Get<AuditOptions>() ?? new AuditOptions();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(config.GetConnectionString("Default"));

            // ═══ TEMA 13 ═══ Jedna linija uključuje automatski audit za celu aplikaciju.
            if (audit.Mode == AuditRezim.Interceptor)
                options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>());
        });

        // Ručni audit radi samo u početnom (Manual) režimu; u Interceptor režimu je "uklonjen".
        if (audit.Mode == AuditRezim.Manual)
            services.AddScoped<IManualAuditService, ManualAuditService>();
        else
            services.AddScoped<IManualAuditService, NoOpManualAuditService>();

        // Repository + Unit of Work
        services.AddScoped<IPacijentRepository, PacijentRepository>();
        services.AddScoped<IPregledRepository, PregledRepository>();
        services.AddScoped<ILekarRepository, LekarRepository>();
        services.AddScoped<ILekRepository, LekRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ASP.NET Core Identity (bez cookie-ja; prijava ide preko JWT-a)
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDevDataService, DevDataService>();

        return services;
    }
}
