using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Users;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DomCoreERP.Repository;
using DomCoreERP.Modules.Accountant;
using DomCoreERP.Modules.TaskManagement;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
    private readonly IUserService _userServ;
    private readonly UserManager<User> _userManager;

    private readonly IAccountantModuleService _accountantService;
    private readonly ITaskManagementModuleService _taskManageServ;
    private readonly DomCoreContext _dbContext;
    //private readonly UnitOfWork _uow;

    public TestController(IUserService userServ, UserManager<User> userManager, /*UnitOfWork uow*/
        IAccountantModuleService accountantService,
        ITaskManagementModuleService taskManageServ,
        DomCoreContext dbContext
    ){
        _userServ = userServ;
        _userManager = userManager;
        _accountantService = accountantService;
        _dbContext = dbContext;
        _taskManageServ = taskManageServ;
        //_uow = uow;
    }

    // [HttpGet]
    // public async Task<IActionResult> GetAllUsers()
    // {
    //     var users = await _userServ.GetPagedAsync(new UserFilterDto(), new PaginationArg());
    //     // var MonthSalary = await _dbContext.MonthSalaries
    //     // .Where(ms=>
    //     //     ms.EmployeeId==new Guid("1316bc10-f492-408a-8d57-1b76881384e2") &&
    //     //     ms.Id != new Guid("1316bc10-f492-408a-8d57-1b76881384e2" )
    //     //     ).ToListAsync();
    //     // MonthSalary.ForEach(ms=> ms.PaidAt = DateTime.Parse("2026-12-06T00:00:00"));
    //     // var MonthSalary = await _dbContext.MonthSalaries
    //     // .FirstOrDefaultAsync(ms=>ms.Id==new Guid("6a052904-b047-40bc-86b3-c88e864ba466"));
    //     // MonthSalary.PaidAt = DateTime.Parse("0001-01-01T00:00:00");
    //     // await _dbContext.SaveChangesAsync();
    //     var acc = await _accountantService.GetAllAsync();
    //     return Ok(acc[0].Id);
    // }
    // Any authenticated user — Employees view products
    //[HttpGet]
    // public async Task<IActionResult> TestGet([FromQuery]AccountantDto dto)
    // {
    //     Console.WriteLine("*******************************************************************");
    //     var user = new User
    //     {
    //         Id = Guid.NewGuid(),
    //         UserName = "amremam",
    //         Email = "amremam",
    //         FullName = "amremam",
    //         IsActive = true,
    //         EmailConfirmed = true,
    //         CreatedAt = DateTime.UtcNow,
    //         SecurityStamp = "helloworld",
    //     };
    //     var result = await _userManager.CreateAsync(user, "Amremam123!");
    //     await _userManager.AddToRoleAsync(user, Roles.SuperAdmin);
    //     return Ok("created**********");
    // }

    // [HttpGet]
    // public async Task<IActionResult> TestGet([FromBody]CreateAccountantDto dto)
    // {
    //     Console.WriteLine("************************************************************");
    //     Console.WriteLine(dto.ToString());
    //     var res = await _accountantService.CreateAsync(dto);
    //     return Ok(res.ToString());

    // }
    [HttpGet]
    public async Task<IActionResult> TestGet()
    {
        var companyId = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        // var dto = new CreateTaskManagementDto
        // {
        //     Points = 3,
        //     CompanyId = companyId
        // };
        // await _taskManageServ.CreateAsync(dto);
        // var users = await _dbContext.Users.Where(u=>u.CompanyId==companyId).ToListAsync();
        // for(int i=0; i<10; i++)
        // {
        //     var dto1 = new CreateCompanyTaskDto
        //     {
        //         Title = "do your job",
        //         Description = "why I made it required",
        //         UserId = users[i%2].Id,
        //         TaskDate = DateOnly.Parse("2026-12-0" + (6 + i%2).ToString())
        //     };
        //     await _taskManageServ.CreateCompanyTaskAsync(dto1);
        // }
        // var tasks = await _dbContext.CompanyTasks.Where(task=>task.TaskDate==DateOnly.Parse("2026-12-06")).ToListAsync();
        // int xx = 0;
        // tasks.ForEach((task) =>
        //     {task.IsCompleted = xx%2>0;
        //     xx++;});
        // await _dbContext.SaveChangesAsync();
        
        

        // var dto2 = new CreateTaskReviewDto
        // {
        //     ReviewDate = DateOnly.Parse("2026-12-06"),
        //     CompanyTmId = (await _dbContext.TaskManagementModules.SingleOrDefaultAsync(
        //         tm=>tm.companyId==companyId
        //     )??throw new KeyNotFoundException("a7a")).Id
        // };
        // await _taskManageServ.CreateTaskReviewAsync(dto2);

        // var dto3 = new CreateTaskReviewDto
        // {
        //     ReviewDate = DateOnly.Parse("2026-12-07"),
        //     CompanyTmId = (await _dbContext.TaskManagementModules.SingleOrDefaultAsync(
        //         tm=>tm.companyId==companyId
        //     )??throw new KeyNotFoundException("a7a")).Id
        // };
        // await _taskManageServ.CreateTaskReviewAsync(dto3);
        var tm = await _dbContext.TaskManagementModules.FirstAsync();
        var reviews = await _dbContext.TaskReviews.Where(rev=>rev.CompanyTmId==tm.Id).ToListAsync();
        return Ok(reviews);
    }
}