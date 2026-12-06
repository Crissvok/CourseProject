using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;

namespace UserManagment.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DepartmentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DepartmentsController(AppDbContext context)
        {
            _context = context;
        }

        // Получить список всех подразделений школы со счётчиком пользователей
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var departments = await _context.Departments
                .AsNoTracking()
                .Select(d => new
                {
                    d.Id,
                    d.Name,
                    d.Description,
                    UsersCount = d.Users.Count
                })
                .ToListAsync();

            return Ok(departments);
        }

        // Создать новое подразделение (только Admin)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Department department)
        {
            if (string.IsNullOrWhiteSpace(department.Name))
                return BadRequest(new { message = "Название подразделения обязательно." });

            await _context.Departments.AddAsync(department);
            await _context.SaveChangesAsync();
            return Ok(department);
        }
    }
}
