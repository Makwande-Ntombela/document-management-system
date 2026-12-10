using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
}
