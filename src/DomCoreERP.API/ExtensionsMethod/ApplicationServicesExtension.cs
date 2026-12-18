using DomCoreERP.Core;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Repositories;
using DomCoreERP.Core.Services;
using DomCoreERP.Modules.Accountant;
using DomCoreERP.Modules.Purchasing;
using DomCoreERP.Modules.TaskManagement;
using DomCoreERP.Repository;
using DomCoreERP.Repository.DataSeeding;
using DomCoreERP.Service;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


public static class ApplicationServicesExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<DomCoreContext>(options =>
            options.UseSqlServer(connectionString)
            , 
            ServiceLifetime.Scoped );

        services.AddIdentity<User, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<DomCoreContext>()
            .AddDefaultTokenProviders(); // to generate token for forgetPassword
        
        services.AddHttpContextAccessor();   // singleton
        
        services.AddScoped<RoleSeeder>();
        services.AddScoped<AdminSeeder>();
        services.AddScoped<DbSeeder>();


        // Repositotries :
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        


        // Services :
        services.AddAutoMapper(typeof(MappingProfile));
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ITokenService, TokenService>();  
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IRetryService, RetryService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IInvoiceService,InvoiceService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IActivityLogger, ActivityLogger>();
        services.AddScoped<IActivityLogService, ActivityLogService>();
        services.AddScoped<IDashboardService, DashboardService>();  

        // modules
        services.AddScoped<IAccountantModuleService, AccountantModuleService>();
        services.AddScoped<ITaskManagementModuleService, TaskManagementModuleService>();
        services.AddScoped<IPurchasingModuleService, PurchasingModuleService>();
        services.AddScoped<IPurchasingOrderService, PurchasingOrderService>();

        


        
        #region Validation Error 
        //before the request comes to controller , check the dto is valid or not , first in pipeline
        // second is the Authorize filter 
        // third is the custom exception middleware
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = (context) =>
            {
                var errors = context.ModelState.Where(P => P.Value.Errors.Count() > 0)
                    .SelectMany(P => P.Value.Errors)
                    .Select(E => E.ErrorMessage)
                    .ToList();
                var ValidationErrorReposonse = new ApiValidationResponse()
                {
                    Errors = errors
                };
                return new BadRequestObjectResult(ValidationErrorReposonse);
        
            };
        }); // For Validation Error 
        #endregion

        return services;
    }
}
