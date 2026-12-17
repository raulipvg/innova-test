using Helpdesk.Application.Features.Tickets;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Helpdesk")
            ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:Helpdesk.");
        services.AddDbContext<HelpdeskDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ITicketRepository, TicketRepository>();
        return services;
    }
}
