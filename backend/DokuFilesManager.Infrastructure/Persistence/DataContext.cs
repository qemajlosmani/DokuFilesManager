using DokuFilesManager.Domain.Entities;
using DokuFilesManager.Domain.Entities.Audit;
using DokuFilesManager.Domain.Entities.Common;
using DokuFilesManager.Domain.Entities.File;
using DokuFilesManager.Domain.Entities.Storage;
using DokuFilesManager.Domain.Entities.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Security.Claims;

namespace DokuFilesManager.Infrastructure.Persistence;

public class DataContext : DbContext
{
    private readonly IHttpContextAccessor _httpContext;
    public DataContext(DbContextOptions<DataContext> options, IHttpContextAccessor httpContext) : base(options)
    {
        _httpContext = httpContext;
    }

    public DbSet<AuditLog> audit_logs => Set<AuditLog>();
    public DbSet<User> users => Set<User>();
    public DbSet<UserGroup> user_groups => Set<UserGroup>();
    public DbSet<UserGroupPermission> user_group_permissions => Set<UserGroupPermission>();
    public DbSet<UserPermissionDefaultTask> user_permission_default_tasks => Set<UserPermissionDefaultTask>();
    public DbSet<CategoryGroupPermission> category_group_permissions => Set<CategoryGroupPermission>();
    public DbSet<RefreshToken> refresh_tokens => Set<RefreshToken>();
    public DbSet<VerificationToken> verification_tokens => Set<VerificationToken>();
    public DbSet<Category> categories => Set<Category>();
    public DbSet<Files> files => Set<Files>();
    public DbSet<FileTag> file_tags => Set<FileTag>();
    public DbSet<FileContent> file_contents => Set<FileContent>();
    public DbSet<AppSetting> app_settings => Set<AppSetting>();
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentUserId = GetCurrentUserId();

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.Entity.GetType() == typeof(AuditLog))
                continue;

            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.created_at = now;
                    entry.Entity.created_by_user_id = currentUserId;
                    entry.Entity.version = 1;
                    break;
                case EntityState.Modified:
                    entry.Entity.modified_at = now;
                    entry.Entity.modified_by_user_id = currentUserId;
                    entry.Entity.version += 1;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    private int? GetCurrentUserId()
    {
        try
        {
            var httpContext = _httpContext.HttpContext;
            if (httpContext == null)
                return null;

            var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                              ?? httpContext.User.FindFirst("sub")?.Value
                              ?? httpContext.User.FindFirst("userId")?.Value
                              ?? httpContext.User.FindFirst("id")?.Value;

            return int.TryParse(userIdClaim, out var userId) ? userId : null;
        }
        catch
        {
            return null;
        }
    }


}
