// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Quartz.Logging;
using System.Globalization;
using Lectory.Server;
using Lectory.Server.Database;

namespace Lectory.Tests
{
    internal class LectoryFactory(TestOpenIdProvider? backchannel = null, string? mediaRoot = null, string? importOrigin = null) : WebApplicationFactory<Program>
    {
        private readonly NpgsqlConnectionStringBuilder _connection = TestConnection();

        public HttpClient CreateBrowser(WebApplicationFactory<Program>? instance = null)
        {
            return (instance ?? this).CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://lectory.test"),
                AllowAutoRedirect = false,
            });
        }

        public WebApplicationFactory<Program> ReplaceContainer()
        {
            return WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            LogContext.SetCurrentLogProvider(NullLoggerFactory.Instance);
            builder.ConfigureAppConfiguration(configuration =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["LECTORY_MEDIA_ROOT"] = mediaRoot,
                    ["LECTORY_TRANSFER_TRUSTED_ORIGINS"] = importOrigin,
                    ["LECTORY_PG_HOST"] = _connection.Host,
                    ["LECTORY_PG_PORT"] = _connection.Port.ToString(CultureInfo.InvariantCulture),
                    ["LECTORY_PG_DATABASE"] = _connection.Database,
                    ["LECTORY_PG_USERNAME"] = _connection.Username,
                    ["LECTORY_PG_PASSWORD"] = _connection.Password,
                });
            });
            if (backchannel is not null)
            {
                builder.ConfigureTestServices(services => services.Configure<OpenIdConnectOptions>(
                    OpenIdConnectDefaults.AuthenticationScheme, options =>
                    {
                        options.BackchannelHttpHandler = backchannel;
                        Func<RemoteFailureContext, Task> handleFailure = options.Events.OnRemoteFailure;
                        options.Events.OnRemoteFailure = context =>
                        {
                            backchannel.CallbackFailure = context.Failure;
                            return handleFailure(context);
                        };
                    }));
            }
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            DbContextOptions<LectoryDbContext> options = new DbContextOptionsBuilder<LectoryDbContext>()
                .UseNpgsql(_connection.ConnectionString).Options;
            await using LectoryDbContext db = new(options);
            await db.Database.EnsureDeletedAsync();
        }

        private static NpgsqlConnectionStringBuilder TestConnection()
        {
            string connection = Environment.GetEnvironmentVariable("LECTORY_TEST_POSTGRES")
                ?? throw new InvalidOperationException("Set LECTORY_TEST_POSTGRES to the PostgreSQL integration test server.");
            return new NpgsqlConnectionStringBuilder(connection)
            {
                Database = $"lectory_test_{Guid.NewGuid():N}",
                Pooling = false,
            };
        }
    }
}
