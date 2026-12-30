using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Server.IISIntegration;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using RiftArena.Models.Contexts;
using RiftArena.Models.Services;
using System;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using RiftArena.Helpers;
using System.IO;
using System.Reflection;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;
using Microsoft.Extensions.Options;
using Camille.RiotGames;

namespace RiftArena;

public class Startup(IConfiguration configuration, IWebHostEnvironment environment)
{
    private IConfiguration Configuration { get; } = configuration;

    // This method gets called by the runtime. Use this method to add services to the container.
    public void ConfigureServices(IServiceCollection services)
    {
            
        services.AddDbContext<RiftArenaContext>(opt =>
        {
            opt
                .UseSqlServer(Configuration.GetConnectionString("RiftArena"))
                .UseLazyLoadingProxies();
        });

        // AppExceptionFilter: service errors (AppException) become 400 { message } instead of 500.
        services.AddControllers(options => options.Filters.Add<AppExceptionFilter>()).AddNewtonsoftJson(options =>
        {
            options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
            // Enums as strings (e.g. "NOT_PUBLISHED"); numbers are still accepted on input.
            options.SerializerSettings.Converters.Add(new Newtonsoft.Json.Converters.StringEnumConverter());
        });

        services.AddCors();
        services.AddAppRateLimits();

        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "RiftARENA", Version = "v1" });

            // "Authorize" in Swagger UI takes the token from api/Users/login, without the "Bearer " prefix.
            c.AddSecurityDefinition(AuthorizeOperationFilter.SchemeId, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "JWT returned by POST api/Users/login."
            });
            c.OperationFilter<AuthorizeOperationFilter>();
        });
        // Describe models as Newtonsoft serializes them ([JsonIgnore], enums as strings).
        services.AddSwaggerGenNewtonsoftSupport();

        /*services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, Options =>
        {
            Options.RequireHttpsMetadata = false;
            Options.SaveToken = true;
            Options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(Encoding.ASCII.GetBytes(Configuration.GetSection("AppSettings:Token").Value)),
                ValidateIssuer = false,
                ValidateAudience = false
            };
        });*/
        // The token is a secret kept out of git (appsettings.json / .env), so it is only read when a
        // request needs it: the build-time OpenAPI generation, which also runs in CI (e.g. CodeQL),
        // starts the app without it.
        services.Configure<AppSettings>(Configuration.GetSection("AppSettings"));

        // configure jwt authentication
        services.AddAuthentication(x =>
            {
                x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AppSettings>>((x, appSettings) =>
            {
                var token = appSettings.Value.Token;
                if (string.IsNullOrWhiteSpace(token))
                    throw new InvalidOperationException("AppSettings:Token is not configured.");

                x.RequireHttpsMetadata = false;
                x.SaveToken = true;
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(token)),
                    ValidateIssuer = false,
                    ValidateAudience = false
                };

                // The API finds the caller by the token's nickname. A token must still name a live
                // account with its user ID: otherwise, once an account is deleted, its tokens would
                // act as whoever registers that nickname next.
                x.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async ctx =>
                    {
                        var nickname = ctx.Principal?.FindFirstValue(ClaimTypes.Name);
                        var exists = int.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                            && nickname != null
                            && await ctx.HttpContext.RequestServices.GetRequiredService<RiftArenaContext>()
                                .Users.AnyAsync(u => u.UserID == userId && u.Nickname == nickname, ctx.HttpContext.RequestAborted);
                        if (!exists)
                            ctx.Fail("The account this token was issued to no longer exists.");
                    }
                };
            });

        // One Camille client for the whole app, so its rate limiter sees every request.
        services.Configure<RiotSettings>(Configuration.GetSection("Riot"));
        services.AddSingleton<IRiotGamesApi>(sp =>
        {
            var apiKey = sp.GetRequiredService<IOptions<RiotSettings>>().Value.ApiKey;
            if (string.IsNullOrWhiteSpace(apiKey))
                sp.GetRequiredService<ILogger<Startup>>().LogWarning("Riot:ApiKey is not set; Riot account features will fail.");
            return RiotGamesApi.NewInstance(apiKey ?? string.Empty);
        });
        if (Configuration.GetValue<bool>("Riot:UseFake"))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Riot:UseFake is only allowed in the Development environment.");
            services.AddScoped<IRiotAccountService, FakeRiotAccountService>();
        }
        else
        {
            services.AddScoped<IRiotAccountService, RiotAccountService>();
        }
        services.AddScoped<IUserService, UserServices>();
        services.AddScoped<ITeamService, TeamServices>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<IRoundRobinService, RoundRobinService>();
        services.AddScoped<IImageStore, ImageStore>();
        services.AddHostedService<AbandonedUploadCleanup>();
        services.AddAuthentication(IISDefaults.AuthenticationScheme);
    }

    // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        if (Configuration.GetValue<bool>("Riot:UseFake"))
            app.ApplicationServices.GetRequiredService<ILogger<Startup>>()
                .LogWarning("Riot:UseFake is on: Riot accounts are made up and verification always passes.");

        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "RiftARENA v1");
            c.RoutePrefix = "swagger";
        });

        // The build starts the app through GetDocument.Insider to write openapi.json; it must not touch the database then.
        var isOpenApiGeneration = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

        if (!isOpenApiGeneration)
        {
            using var scope = app.ApplicationServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RiftArenaContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Startup>>();

            // Migrate() also creates the database on a fresh server, where CanConnect() would be false.
            try
            {
                db.Database.Migrate();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Database is not reachable; skipping migrations. Update the connection string or start the SQL Server container before calling the API.");
            }
        }

        app.UseHttpsRedirection();

        app.UseStaticFiles();

        // Uploaded posters. Only images are accepted now, but older uploads may be anything, so the
        // browser is told not to guess types and to run nothing it is served from here.
        var imagesRoot = ImageStore.RootFor(env);
        Directory.CreateDirectory(imagesRoot);
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(imagesRoot),
            RequestPath = new PathString(ImageStore.RequestPath),
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
                ctx.Context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            }
        });


        app.UseRouting();
            
        // global cors policy
        app.UseCors(x => x
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());

        app.UseAuthentication();
        // After authentication, so per-user limits know who is calling; posters served above don't count.
        app.UseRateLimiter();
        app.UseAuthorization();
            

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}