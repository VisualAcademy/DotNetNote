using StartupPerformance = DotNetNote.Diagnostics.StartupPerformance;
using Azunt.AttachmentManagement;
using Azunt.BundleManagement;
using Azunt.ConclusionManagement;
using Azunt.DefaultAttachmentManagement;
using Azunt.EmployeeManagement;
using Azunt.Endpoints;
using Azunt.InstructionManagement;
using Azunt.Models.Enums;
using Azunt.NoteManagement;
using Azunt.ReasonManagement;
using Azunt.ResourceManagement;
using Azunt.Services.Terminology;
using Azunt.TenantSettingManagement;
using Azunt.Web.Infrastructure.Extensions;
using Azunt.Web.Infrastructures;
using Azunt.Web.Policies;
using Azunt.Web.Services;
using Azunt.Web.Services.Interfaces;
using Azunt.Web.Settings;
using Dalbodre;
using DotNetNote.Common;
using DotNetNote.Components.Account;
using DotNetNote.Controllers.Articles;
using DotNetNote.Endpoints;
using DotNetNote.Models.Buyers;
using DotNetNote.Models.Categories;
using DotNetNote.Models.Companies;
using DotNetNote.Models.Exams;
using DotNetNote.Models.Ideas;
using DotNetNote.Models.Notes;
using DotNetNote.Models.Notifications;
using DotNetNote.Models.RecruitManager;
using DotNetNote.Records;
using DotNetNote.Repositories;
using DotNetNote.Rules;
using DotNetNote.Services.Interfaces;
using DotNetNote.Services.Tasks;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Routing;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Sinks.MSSqlServer;
using System.Net.Http.Headers;
using VisualAcademy.Models.Configuration;
using ConclusionRepositoryMode = Azunt.ConclusionManagement.ConclusionServicesRegistrationExtensions.RepositoryMode;
using ReasonRepositoryMode = Azunt.ReasonManagement.ReasonServicesRegistrationExtensions.RepositoryMode;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var startupClock = System.Diagnostics.Stopwatch.StartNew();
        var builder = WebApplication.CreateBuilder(args);
        StartupPerformance.Initialize(builder.Environment.IsDevelopment() &&
            builder.Configuration.GetValue<bool>("Diagnostics:StartupPerformance", true), startupClock);
        StartupPerformance.Mark("WebApplication.CreateBuilder completed");

        // ---------------------------------------------------------
        // Database connection
        // ---------------------------------------------------------
        var connectionString =
            builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");

        // ---------------------------------------------------------
        // Azunt.AttachmentManagement
        //
        // Dapper mode is recommended for the first DotNetNote exercise
        // because it does not need to share the existing application DbContext.
        // ---------------------------------------------------------
        using (StartupPerformance.Measure("DI: AttachmentManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForAttachmentApp(
                connectionString,
                AttachmentServicesRegistrationExtensions.RepositoryMode.Dapper);
        }


        builder.Services.AddSingleton<IAssetRecordRepository, AssetRecordRepository>();


        // ---------------------------------------------------------
        // Azunt.BundleManagement 1.0.0
        //
        // DotNetNote.com is used as a UI test host, so Bundle CRUD
        // runs against the package's shared EF Core In-Memory store.
        // The physical dbo.Bundles schema is still ensured separately
        // in DefaultConnection at application startup.
        // ---------------------------------------------------------
        using (StartupPerformance.Measure("DI: BundleManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForBundleApp(
                BundleServicesRegistrationExtensions.RepositoryMode.EfCoreInMemory);
        }

        var defaultConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

        #region Reasons and Conclusions
        using (StartupPerformance.Measure("DI: ReasonManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForReasonApp(defaultConnectionString, ReasonRepositoryMode.EfCoreSqlServer); 
        }
        using (StartupPerformance.Measure("DI: ConclusionManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForConclusionApp(defaultConnectionString, ConclusionRepositoryMode.EfCoreSqlServer);
        }
        #endregion

        using (StartupPerformance.Measure("DI: InstructionManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForInstructionApp(defaultConnectionString, InstructionRepositoryMode.EfCoreSqlServer);
        }

        // 테넌트 설정 바인딩
        builder.Services.Configure<TenantSettings>(
            builder.Configuration.GetSection("TenantSettings"));

        #region Terminology
        // Terminology 설정 바인딩
        builder.Services.Configure<TerminologySettings>(builder.Configuration);
        // Terminology 서비스 등록
        builder.Services.AddSingleton<ITerminologyService, TerminologyService>();
        #endregion

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents(options =>
            {
                options.DetailedErrors = true;
            });
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddScoped<IdentityUserAccessor>();
        builder.Services.AddScoped<IdentityRedirectManager>();
        builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();



        // -------------------------------------------------
        // Azure Blob Storage settings (for invoice PDF files)
        // -------------------------------------------------
        builder.Services.Configure<AzureBlobSettings>(
            builder.Configuration.GetSection("AzureBlob"));



        //builder.Services.AddAuthentication(options =>
        //{
        //    options.DefaultScheme = IdentityConstants.ApplicationScheme;
        //    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
        //})
        //    .AddIdentityCookies();

        // ConfigureServices
        builder.Services.AddFluentUIComponents();

        builder.Services.AddDbContext<DotNetNote.Components.TodoContext>(options =>
            options.UseInMemoryDatabase("TodoList"));
        using (StartupPerformance.Measure("DI: ConfigureServicesAsync (total)"))
        {
            await ConfigureServicesAsync(builder.Services, builder.Configuration);
        }

        // ITaskService를 DI 컨테이너에 등록
        builder.Services.AddSingleton<ITaskService, TaskService>();

        // HttpClient 등록
        builder.Services.AddHttpClient();

        // Typed HttpClient demo
        builder.Services.AddHttpClient<HttpClientDemoController>();

        // Azure Translator 설정 바인딩
        builder.Services.Configure<AzureTranslatorSettings>(builder.Configuration.GetSection("AzureTranslator"));
        builder.Services.AddSingleton(resolver => resolver.GetRequiredService<IOptions<AzureTranslatorSettings>>().Value);

        #region Note Module Test
        var defaultConnStr = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing in configuration.");

        using (StartupPerformance.Measure("DI: NoteManagement"))
        {
            builder.Services.AddDependencyInjectionContainerForNoteApp(defaultConnStr, Azunt.Models.Enums.RepositoryMode.EfCore);
        }
        //builder.Services.AddScoped<INoteStorageService, LocalNoteStorageService>(); 
        #endregion





        #region Serilog
        // 1. Serilog 컬럼 옵션 정의
        var columnOptions = new ColumnOptions
        {
            Store = new List<StandardColumn>
            {
                StandardColumn.Message,
                StandardColumn.MessageTemplate,
                StandardColumn.Level,
                StandardColumn.TimeStamp,
                StandardColumn.Exception,
                StandardColumn.Properties
            }
        };

        // 2. 로그 구성
        StartupPerformance.Mark("Serilog configuration starting");
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.MSSqlServer(
                connectionString: builder.Configuration.GetConnectionString("DefaultConnection"),
                sinkOptions: new MSSqlServerSinkOptions
                {
                    TableName = "AppLogs",
                    AutoCreateSqlTable = true // 이미 테이블이 존재하므로 false
                },
                restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Error,
                columnOptions: columnOptions
            )
            .Enrich.FromLogContext()
            .CreateLogger();

        // 3. Serilog를 ASP.NET Core 로그로 사용하도록 등록
        builder.Host.UseSerilog();
        StartupPerformance.Mark("Serilog configuration completed");
        #endregion




        // 최신 권장 방식: HttpClientFactory 등록
        builder.Services.AddHttpClient("egress-ip", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Azunt-EgressIp/1.0");
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));
        });


        #region Background Service
        // appsettings 바인딩
        builder.Services.Configure<BackgroundScreeningOptions>(
            builder.Configuration.GetSection("BackgroundScreening"));

        // 정책 서비스 DI
        builder.Services.AddScoped<IBackgroundScreeningPolicy, BackgroundScreeningPolicy>();
        #endregion


        // 기본 연결 문자열로 모듈 등록 (Service/DbContextFactory 등)
        using (StartupPerformance.Measure("DI: TenantSettings"))
        {
            builder.Services.AddTenantSettingsModule(builder.Configuration);
        }


        // 공통 DI 묶음
        using (StartupPerformance.Measure("DI: AddAzuntWeb"))
        {
            builder.Services.AddAzuntWeb(builder.Configuration);
        }


        builder.Services.AddDbContext<LogsDbContext>(opt =>
            opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        builder.Services.AddScoped<IPhotoLogService, InMemoryPhotoLogService>();

        // Standalone development health checks (formerly Aspire ServiceDefaults).
        builder.Services.AddHealthChecks()
            .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), tags: ["live"]);

        StartupPerformance.Mark("Service registration completed; builder.Build starting");
        var app = builder.Build();
        StartupPerformance.Mark("builder.Build completed");

        if (StartupPerformance.Enabled)
        {
            app.Lifetime.ApplicationStarted.Register(() =>
                StartupPerformance.Mark("ApplicationStarted"));

            // Measure the first home-page GET, including MVC rendering and database reads.
            var firstHomeRequest = 0;
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path.Value;
                if (Microsoft.AspNetCore.Http.HttpMethods.IsGet(context.Request.Method) &&
                    (string.Equals(path, "/", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(path, "/Home", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(path, "/Home/Index", StringComparison.OrdinalIgnoreCase)) &&
                    Interlocked.CompareExchange(ref firstHomeRequest, 1, 0) == 0)
                {
                    using (StartupPerformance.Measure("HTTP: first homepage GET (server pipeline)"))
                    {
                        await next(context);
                    }
                }
                else
                {
                    await next(context);
                }
            });
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapHealthChecks("/health");
            app.MapHealthChecks("/alive", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("live")
            });
        }


        // ---------------------------------------------------------
        // Azunt.BundleManagement schema initialization
        //
        // CRUD above intentionally uses In-Memory for this test site.
        // This initializer is independent from the CRUD store and only
        // guarantees that DefaultConnection contains dbo.Bundles.
        // EnsureAsync is idempotent: it creates the table when missing
        // and safely ensures the package's common columns/defaults/indexes.
        // ---------------------------------------------------------
        await using (var bundleSchemaScope = app.Services.CreateAsyncScope())
        {
            var bundlesTableBuilder =
                bundleSchemaScope.ServiceProvider.GetRequiredService<BundlesTableBuilder>();

            using (StartupPerformance.Measure("DB: BundlesTableBuilder"))
        {
            await bundlesTableBuilder.EnsureAsync(connectionString);
        }
        }


        // ---------------------------------------------------------
        // Install or enhance dbo.Attachments before accepting requests
        // ---------------------------------------------------------
        var initializeSchema =
            app.Configuration.GetValue<bool>(
                "AttachmentManagement:InitializeSchemaOnStartup");

        if (initializeSchema)
        {
            await using var scope = app.Services.CreateAsyncScope();

            var attachmentsTableBuilder =
                scope.ServiceProvider
                    .GetRequiredService<AttachmentsTableBuilder>();

            var ensureIndexes =
                app.Configuration.GetValue<bool>(
                    "AttachmentManagement:EnsureIndexes");

            using (StartupPerformance.Measure("DB: AttachmentsTableBuilder"))
            {
                await attachmentsTableBuilder.EnsureAsync(
                    connectionString,
                    ensureIndexes);
            }
        }



        using (var scope = app.Services.CreateScope())
        {
            using (StartupPerformance.Measure("DB: InstructionsTableBuilder"))
            {
                InstructionsTableBuilder.Run(scope.ServiceProvider, forMaster: true);
            }
        }

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }


        // <TodoComponent>
        using (var scope = app.Services.CreateScope())
        {
            var scopedServices = scope.ServiceProvider;
            var todo = scopedServices.GetRequiredService<DotNetNote.Components.TodoContext>();
            // 여기서 todoContext 사용
            if (todo != null)
            {
                todo.Todos.Add(new DotNetNote.Components.Todo { Id = -2, Title = "Angular", IsDone = false });
                todo.Todos.Add(new DotNetNote.Components.Todo { Id = -1, Title = "ASP.NET Core", IsDone = true });
                using (StartupPerformance.Measure("DB: Todo InMemory SaveChanges"))
                {
                    todo.SaveChanges();
                }
            }
        }
        // </TodoComponent>

        // Configure
        using (StartupPerformance.Measure("Configure pipeline and database (total)"))
        {
            Configure(app, app.Environment, app.Services);
        }

        #region ASP.NET Core Web API with Minimal APIs 
        {
            // URL 재작성(Rewriting) 미들웨어 사용하기
            app.UseRewriter(new RewriteOptions().AddRedirect("tasks/(.*)", "todos/"));

            // 사용자 정의 미들웨어 만들어보기 
            app.Use(async (context, next) =>
            {
                Console.WriteLine($"[{context.Request.Method} {context.Request.Path} {DateTime.UtcNow}] Started.");
                await next(context);
                Console.WriteLine($"[{context.Request.Method} {context.Request.Path} {DateTime.UtcNow}] Finished.");
            });

            #region Back-End Web Development with .NET
            // TODO 리스트를 저장할 메모리 리스트
            var todos = new List<TodoRecord>();

            // 전체 TODO 목록 가져오기
            app.MapGet("/todos", () => todos);

            // 특정 ID의 TODO 항목 가져오기
            app.MapGet("/todos/{id}", Results<Ok<TodoRecord>, NotFound> (int id) =>
            {
                var targetTodo = todos.SingleOrDefault(x => x.Id == id);
                return targetTodo is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(targetTodo);
            });

            // 새로운 TODO 항목 추가
            app.MapPost("/todos", (TodoRecord task) =>
            {
                todos.Add(task);
                return TypedResults.Created($"/todos/{task.Id}", task);
            });

            // 특정 ID의 TODO 항목 업데이트
            app.MapPut("/todos/{id}", (int id, TodoRecord updatedTodo) =>
            {
                var index = todos.FindIndex(t => t.Id == id);
                if (index == -1)
                {
                    return Results.NotFound();
                }

                // 새로운 TodoRecord를 생성하고 기존 리스트에 할당
                todos[index] = todos[index] with
                {
                    Name = updatedTodo.Name,
                    DueDate = updatedTodo.DueDate,
                    IsCompleted = updatedTodo.IsCompleted
                };

                return Results.Ok(todos[index]);
            });

            // 특정 ID의 TODO 항목 삭제
            app.MapDelete("/todos/{id}", (int id) =>
            {
                todos.RemoveAll(t => id == t.Id);
                return TypedResults.NoContent();
            });
            #endregion

            #region Endpoint Filter demo
            // 새로운 TODO 항목 추가
            app.MapPost("/todoswithvalidation", (TodoRecord task) =>
            {
                todos.Add(task);
                return TypedResults.Created($"/todos/{task.Id}", task);
            })
            .AddEndpointFilter(async (context, next) =>
            {
                var taskArgument = context.GetArgument<TodoRecord>(0);
                var errors = new Dictionary<string, string[]>();
                if (taskArgument.DueDate < DateTime.UtcNow)
                {
                    errors.Add(nameof(TodoRecord.DueDate), ["Cannot have due date in the past."]);
                }
                if (taskArgument.IsCompleted)
                {
                    errors.Add(nameof(TodoRecord.IsCompleted), ["Cannot add completed todo."]);
                }

                if (errors.Count > 0)
                {
                    return Results.ValidationProblem(errors);
                }

                return await next(context);
            });
            #endregion
        }
        {
            #region Endpoint with DI
            // 전체 TODO 목록 가져오기 (DI 사용)
            app.MapGet("/di/todos", (ITaskService taskService) =>
            {
                return taskService.GetTodos();
            });

            // 특정 ID의 TODO 항목 가져오기 (DI 사용)
            app.MapGet("/di/todos/{id}", (int id, ITaskService taskService) =>
            {
                var todo = taskService.GetTodoById(id);
                return todo is null ? Results.NotFound() : Results.Ok(todo);
            });

            // 새로운 TODO 항목 추가 (DI 사용)
            app.MapPost("/di/todos", (TodoRecord task, ITaskService taskService) =>
            {
                var addedTask = taskService.AddTodo(task);
                return Results.Created($"/di/todos/{addedTask.Id}", addedTask);
            });

            // 특정 ID의 TODO 항목 삭제 (DI 사용)
            app.MapDelete("/di/todos/{id}", (int id, ITaskService taskService) =>
            {
                taskService.DeleteTodoById(id);
                return Results.NoContent();
            });
            #endregion
        }
        #endregion


        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        // Add additional endpoints required by the Identity /Account Razor components.
        app.MapAdditionalIdentityEndpoints();



        // 엔드포인트 등록
        app.MapIsoCountriesEndpoint();
        app.MapApplicantsEndpoint();
        app.MapClientProductsEndpoint();
        app.MapOrdersEndpoint();
        app.MapOrderResultsEndpoint();
        app.MapProductFieldsEndpoint();


        // nullable 경고 억제: app은 실제로 null이 아님
        app!.MapDiagnosticsEndpoints();

        // Minimal APIs
        app.MapAzuntMinimalApis();

        app.MapControllers();

        StartupPerformance.Mark("Endpoint registration completed; app.Run starting");
        app.Run();
    }

    private static async Task ConfigureServicesAsync(IServiceCollection services, IConfiguration Configuration)
    {
        services.AddIdentity<ApplicationUser, ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        //services.AddDbContext<DotNetNote.Components.TodoContext>(opt => opt.UseInMemoryDatabase("TodoList"));
        services.AddHttpContextAccessor();

        services.AddControllersWithViews();

        services.AddRazorPages();



        #region Companies
        services.AddDbContext<CompanyContext>(options =>
            options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
        services.AddTransient<ICompanyRepository, CompanyRepositoryEntityFramework>();
        //// EF Core DbContext
        //builder.Services.AddDbContext<CompanyContext>(options =>
        //    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        //// 리포지토리 선택(한 가지만 등록해서 사용)
        //builder.Services.AddScoped<ICompanyRepository, CompanyRepositoryEntityFramework>();
        //// 또는
        //// builder.Services.AddScoped<ICompanyRepository>(sp => 
        ////     new CompanyRepositoryDapper(builder.Configuration.GetConnectionString("DefaultConnection")));
        //// 또는
        //// builder.Services.AddScoped<ICompanyRepository>(sp => 
        ////     new CompanyRepositoryAdo(builder.Configuration.GetConnectionString("DefaultConnection"))); 
        #endregion



        services.Configure<DotNetNoteSettings>(Configuration.GetSection("DotNetNoteSettings"));
        services.AddSession(options => { options.IdleTimeout = TimeSpan.FromMinutes(30); });

        services.AddAuthentication("Cookies")
            .AddCookie(options =>
            {
                options.LoginPath = "/User/Login/";
                options.AccessDeniedPath = "/User/Forbidden/";
            })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                // SymmetricSecurityKey 설정값 null/empty 방어 (CS8604 제거)
                var symmetricSecurityKey = Configuration["SymmetricSecurityKey"];
                if (string.IsNullOrWhiteSpace(symmetricSecurityKey))
                {
                    throw new InvalidOperationException(
                        "Configuration key 'SymmetricSecurityKey' is missing or empty.");
                }

                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    ValidateIssuer = false,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(symmetricSecurityKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                };
            });

        services.AddTransient<ISignRepository, SignRepositoryInMemory>();


        #region Read SiteAdmin from configuration
        var siteAdminId = Configuration["DotNetNoteSettings:SiteAdmin"]
            ?? throw new InvalidOperationException("Missing configuration: SiteAdmin");
        #endregion

        #region Authorization Policy Configuration
        // ASP.NET Core 애플리케이션에서 권한 정책을 정의합니다.
        services.AddAuthorization(options =>
        {
            // Legacy DotNetNote policies use the /User/Login cookie, not Identity.Application.
            options.AddPolicy("Users", policy =>
                policy.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme)
                      .RequireAuthenticatedUser()
                      .RequireRole("Users"));
            options.AddPolicy("Administrators", policy =>
                policy.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme)
                      .RequireAuthenticatedUser()
                      .RequireRole("Users")
                      .RequireClaim("UserId", siteAdminId));

            // "AdminOnly" 정책: "Administrators" 역할을 가진 사용자만 접근 가능
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Administrators"));

            // "ManagerOnly" 정책: "Managers" 역할을 가진 사용자만 접근 가능
            options.AddPolicy("ManagerOnly", policy => policy.RequireRole("Managers"));
        });
        #endregion


        services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder.WithOrigins("https://localhost:3000");
            });
        });

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
        services.Configure<IdentityOptions>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            options.User.RequireUniqueEmail = true;
        });
        services.AddDbContext<DotNetNoteContext>(options => options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
        services.AddDbContext<TechContext>(options => options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
        services.AddDbContext<DotNetNote.DashboardContext>(options => options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
        services.AddDbContext<VisualAcademy.Models.TextMessages.TextMessageAppDbContext>(options => options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

        #region AspNetUsers 테이블에 새로운 컬럼 추가 
        //var aspNetUsersTableAddColumn = new AspNetUsersTableEnhancer(Configuration.GetConnectionString("DefaultConnection"));
        //aspNetUsersTableAddColumn.AddShowInDropdownColumnIfNotExists(); 
        #endregion

        #region Ensure the columns exist in the AspNetUsers table.

        var userTableConnectionString =
            Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");

        var userTableEnhancer = new UserTableEnhancer(userTableConnectionString);

        using (StartupPerformance.Measure("DB: UserTableEnhancer"))
        {
            await userTableEnhancer.EnsureUserTableColumnsAsync();
        }

        #endregion

        // 의존성 주입 컨테이너 설정 호출
        using (StartupPerformance.Measure("DI: DependencyInjectionContainer"))
        {
            DependencyInjectionContainer(services, Configuration);
        }

        // HttpClient 등록
        // HttpClient 인스턴스를 DI(Dependency Injection) 컨테이너에 등록하여 재사용성을 높임
        services.AddHttpClient();

        services.AddScoped<IEmployeeLicenseNumberService, EmployeeLicenseNumberService>();
        services.AddScoped<IVendorEmployeeLicenseNumberService, VendorEmployeeLicenseNumberService>();
        services.AddScoped<IVendorLicenseNumberService, VendorLicenseNumberService>();
    }

    private static void Configure(IApplicationBuilder app, IWebHostEnvironment env, IServiceProvider serviceProvider)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        //app.UseDefaultFiles(); // 기본 파일을 사용하도록 설정: 아래 UseStaticFiles()만 사용
        // Public DocFX documentation is served separately from MVC and Blazor.
        DotNetNote.Documentation.DocFxDocumentation.UseDotNetNoteDocs(app, env);
        app.UseStaticFiles();
        //app.MapStaticAssets();



        app.UseRouting();
        app.UseRewriter(new RewriteOptions().Add(new RedirectAzureWebsitesRule()).AddRedirectToWwwPermanent());
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseAntiforgery();

        app.UseSession();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapRazorPages();
            endpoints.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            endpoints.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
        });







        #region 데이터베이스 및 인증 스키마 초기화
        var config = app.ApplicationServices.GetRequiredService<IConfiguration>();
        bool initializeDatabase = config.GetValue<bool>("Database:InitializeOnStartup");

        if (initializeDatabase)
        {
            using (StartupPerformance.Measure("DB: DatabaseInitializer (total)"))
            {
                DatabaseInitializer.Initialize(app.ApplicationServices);
            }
        }
        else
        {
            Console.WriteLine("Database initialization is skipped (Database:InitializeOnStartup = false)");
        }
        #endregion



        #region Employees 테이블 초기화/보강 및 시드 (DbInitItem 클래스 없이)
        try
        {
            var cfg = app.ApplicationServices.GetRequiredService<IConfiguration>();
            var employeesSection = cfg.GetSection("Database:Initializers")
                                      .GetChildren()
                                      .FirstOrDefault(x =>
                                          string.Equals(x["Name"], "Employees", StringComparison.OrdinalIgnoreCase));

            if (employeesSection != null)
            {
                bool forMaster = bool.TryParse(employeesSection["ForMaster"], out var fm) ? fm : false;
                bool enableSeeding = bool.TryParse(employeesSection["EnableSeeding"], out var es) ? es : false; // 기본값 false

                using (StartupPerformance.Measure("DB: EmployeesTableBuilder"))
                {
                    EmployeesTableBuilder.Run(app.ApplicationServices, forMaster: forMaster, enableSeeding: enableSeeding);
                }

                Console.WriteLine(
                    $"Employees table initialization finished. Target={(forMaster ? "Master" : "Tenants")}, Seed={enableSeeding}"
                );
            }
            else
            {
                Console.WriteLine("Employees initializer not configured in Database:Initializers. Skipped.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Employees table initialization failed: {ex.Message}");
        }
        #endregion

        #region Employees 테이블에 LicenseNumberSort 컬럼 및 인덱스 추가
        // 2026-05-31
        // Azunt.EmployeeManagement NuGet package initializer
        // 기존 Employees 테이블이 있는 테넌트 DB에 LicenseNumberSort 컬럼과 인덱스를 보장합니다.
        try
        {
            using (StartupPerformance.Measure("DB: EmployeesLicenseNumberSortBuilder"))
            {
                EmployeesLicenseNumberSortBuilder.Run(
                    app.ApplicationServices,
                    forMaster: true);
            }

            Console.WriteLine("Employees LicenseNumberSort column and index initialization finished. Target=Tenants");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[EmployeesLicenseNumberSortBuilder] Startup failed: {ex.Message}");
        }
        #endregion
    }

    private static void DependencyInjectionContainer(IServiceCollection services, IConfiguration Configuration)
    {
        #region ASP.NET Core 쿠키 인증으로 회원 관리 기능 구현하기
        // 34.10. ASP.NET Core 쿠키 인증으로 회원 관리 기능 구현하기
        services.AddSingleton<IUserRepository>(new UserRepository(Configuration.GetConnectionString("DefaultConnection")));
        #endregion

        services.AddTransient<ILoginFailedRepository, LoginFailedRepository>();
        services.AddTransient<ILoginFailedManager, LoginFailedManager>();
        services.AddTransient<IUserModelRepository, UserModelRepository>();

        services.AddSingleton<IBuyerRepository>(new BuyerRepository(Configuration.GetConnectionString("DefaultConnection")));

        // 컬렉션 형태의 데이터를 인-메모리 또는 DB에서 가져오는 초간단 리포지토리 패턴
        services.AddTransient<IVariableRepository, VariableRepositoryInMemory>();

        services.AddTransient<IIdeaRepository, IdeaRepository>();
        services.AddTransient<DotNetNote.Models.DataFinder>();

        // AddSingleton 메서드로 의존성 주입 사용하기_DI 사용을 위한 기본 설정 단계 살펴보기
        // AddSingletonDemoController.cs 클래스에서 IInfoService 인터페이스 사용
        //[DI] InfoService 클래스 의존성 주입
        services.AddSingleton<InfoService>();
        services.AddSingleton<IInfoService, InfoService>();

        services.AddTransient<ICopyrightService, CopyrightService>();
        services.AddSingleton<CopyrightService>();
        services.AddTransient<GuidService>();
        services.AddTransient<IGuidService, GuidService>();
        services.AddTransient<ITransientGuidService, TransientGuidService>();
        services.AddScoped<IScopedGuidService, ScopedGuidService>();
        services.AddSingleton<ISingletonGuidService, SingletonGuidService>();
        services.AddTransient<ICommunityCampJoinMemberRepository, CommunityCampJoinMemberRepository>();
        services.AddTransient<DotNetNote.Models.Notes.INoteRepository, DotNetNote.Models.Notes.NoteRepository>();
        services.AddTransient<INoteCommentRepository, NoteCommentRepository>();
        services.AddTransient<MaximServiceRepository, MaximServiceRepository>();
        services.AddTransient<ITechRepositoryEf, TechRepositoryEf>();
        services.AddTransient<IAttendeeRepository, AttendeeRepository>();
        
        //services.AddSingleton<AttendeeApp.Models.IAttendeeRepository>(new AttendeeApp.Models.AttendeeRepository(Configuration.GetConnectionString("DefaultConnection")));
        services.AddSingleton<AttendeeApp.Models.IAttendeeRepository>(
            new AttendeeApp.Models.AttendeeRepository(
                Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection connection string is not configured.")
            )
        );

        services.AddTransient<IRecruitSettingRepository, RecruitSettingRepository>();
        services.AddTransient<IRecruitRegistrationRepository, RecruitRegistrationRepository>();
        services.AddTransient<IOneRepository, OneRepository>();
        services.AddTransient<ITwoRepository, TwoRepository>();
        services.AddTransient<IThreeRepository, ThreeRepository>();
        services.AddTransient<IFourRepository, FourRepository>();
        services.AddTransient<IFiveRepository, FiveRepository>();
        services.AddTransient<IQuestionRepository, QuestionRepository>();
        services.AddTransient<IHeroRepository, HeroRepository>();
        services.AddTransient<ICharacterRepository, CharacterRepository>();
        services.AddTransient<IPointRepository, PointRepositoryInMemory>();
        services.AddTransient<IPointLogRepository, PointLogRepository>();

        // 종속성 주입(의존성 주입, DI)을 사용하여 컬렉션 컬렉션 형태의 데이터 출력하기
        // ListOfCategoryController.cs 클래스에서 ICategoryRepository 인터페이스 사용
        services.AddTransient<ICategoryRepository, CategoryRepositoryInMemory>();

        services.AddTransient<DotNetSale.Models.ICategoryRepository, DotNetSale.Models.CategoryRepositoryInMemory>();
        services.AddTransient<IGoodsRepository, GoodsRepository>();
        services.AddSingleton<ICompanyRepository>(new CompanyRepositoryAdo(Configuration.GetConnectionString("DefaultConnection")));
        services.AddTransient<IMyNotificationRepository>(
            serviceProvider => new MyNotificationRepository(Configuration.GetConnectionString("DefaultConnection"))
        );
        services.AddTransient<IUrlRepository, UrlRepository>();
        services.AddTransient<IBlogService, FileBlogService>();


        #region ResourceManagement 
        // Resource 모듈 등록 (AdoNet 모드 선택)
        var defaultConnection = Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(defaultConnection))
            throw new InvalidOperationException("DefaultConnection is not configured in appsettings.json");
        services.AddDependencyInjectionContainerForResourceApp(defaultConnection, Azunt.Models.Enums.RepositoryMode.EfCore);
        services.AddTransient<ResourceAppDbContextFactory>();
        #endregion

        #region Default Attachment Management 
        var connDefaultAttachment = Configuration.GetConnectionString("DefaultConnection");
        // 첨부파일 관리 모듈 등록: 기본 CRUD 코드
        services.AddDependencyInjectionContainerForDefaultAttachmentApp(
            connDefaultAttachment!,
            mode: RepositoryMode.EfCore);

        // DbContextFactory는 리포지토리 내부에서 DbContext 생성을 위해 사용됨
        services.AddTransient<DefaultAttachmentDbContextFactory>();
        #endregion
    }
}

public partial class Program
{

}
