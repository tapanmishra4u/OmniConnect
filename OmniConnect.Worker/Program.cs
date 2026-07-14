using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OmniConnect.Core.Models;
using OmniConnect.Infrastructure.Data;
using OmniConnect.Worker;
using System.Threading.Channels;

var builder = Host.CreateApplicationBuilder(args);

// Add DbContext
builder.Services.AddDbContext<OmniConnectContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register webhook channel (same instance shared with API)
builder.Services.AddSingleton(Channel.CreateUnbounded<WebhookEvent>());

// Register HttpClient for webhook delivery
builder.Services.AddHttpClient("WebhookClient");

// Register WebhookWorker as hosted service
builder.Services.AddHostedService<WebhookWorker>();

var host = builder.Build();
host.Run();
