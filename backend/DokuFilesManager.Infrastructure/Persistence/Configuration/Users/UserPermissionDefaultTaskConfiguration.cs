using DokuFilesManager.Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace DokuFilesManager.Infrastructure.Persistence.Configuration.Users;

public class UserPermissionDefaultTaskConfiguration : IEntityTypeConfiguration<UserPermissionDefaultTask>
{
    public void Configure(EntityTypeBuilder<UserPermissionDefaultTask> builder)
    {
        builder.ToTable("user_permission_default_tasks");

        builder.HasKey(x => x.UserPermissionDefaultTaskId);

        builder.Property(x => x.UserPermissionDefaultTaskId)
            .HasColumnName("user_permission_default_task_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.TaskName)
            .HasColumnName("task_name")
            .IsRequired()
            .HasMaxLength(100)
            .HasColumnType("varchar(100)");

        builder.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .IsRequired()
            .HasMaxLength(100)
            .HasColumnType("varchar(100)");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(250)
            .HasColumnType("varchar(250)");

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.SortOrder)
            .HasColumnName("sort_order")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.Category)
            .HasColumnName("category")
            .IsRequired()
            .HasMaxLength(100)
            .HasColumnType("varchar(100)")
            .HasDefaultValue("General");

        // Relationships
        builder.HasMany(x => x.UserGroupPermissions)
            .WithOne(x => x.UserPermissionDefaultTask)
            .HasForeignKey(x => x.UserPermissionDefaultTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => x.TaskName)
            .IsUnique();

        builder.HasIndex(x => x.Category);
        builder.HasIndex(x => x.IsActive);
        builder.HasIndex(x => x.SortOrder);


        // Seed-Example Entries - You can seed more entries as needed
        builder.HasData(
            // ── Files ────────────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 1,
                TaskName = "files",
                DisplayName = "Files",
                Description = "Upload, view, download, rename, move, star, and delete files",
                IsActive = true,
                SortOrder = 1,
                Category = "Files"
            },
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 2,
                TaskName = "files.email",
                DisplayName = "Send File by Email",
                Description = "Send files to external recipients via email",
                IsActive = true,
                SortOrder = 2,
                Category = "Files"
            },
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 3,
                TaskName = "files.extraction",
                DisplayName = "Text Extraction / OCR",
                Description = "Trigger and retry OCR / text-extraction jobs on files",
                IsActive = true,
                SortOrder = 3,
                Category = "Files"
            },

            // ── Categories ───────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 4,
                TaskName = "categories",
                DisplayName = "Categories",
                Description = "Create, view, update, and delete file categories",
                IsActive = true,
                SortOrder = 10,
                Category = "Categories"
            },
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 5,
                TaskName = "categories.sync",
                DisplayName = "Sync Storage",
                Description = "Synchronise categories with the underlying storage provider",
                IsActive = true,
                SortOrder = 11,
                Category = "Categories"
            },

            // ── Users ─────────────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 6,
                TaskName = "users",
                DisplayName = "Users",
                Description = "Invite, view, update, lock/unlock, and delete user accounts",
                IsActive = true,
                SortOrder = 20,
                Category = "Users"
            },

            // ── Permissions ──────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 7,
                TaskName = "permissions.groups",
                DisplayName = "Permission Groups",
                Description = "Create, view, update, and delete permission groups",
                IsActive = true,
                SortOrder = 30,
                Category = "Permissions"
            },
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 8,
                TaskName = "permissions.assignments",
                DisplayName = "Permission Assignments",
                Description = "Read and set per-group permission assignments",
                IsActive = true,
                SortOrder = 31,
                Category = "Permissions"
            },

            // ── Settings ─────────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 9,
                TaskName = "settings",
                DisplayName = "Application Settings",
                Description = "Read and update application-wide configuration settings",
                IsActive = true,
                SortOrder = 40,
                Category = "Settings"
            },

            // ── Dashboard ────────────────────────────────────────────────────────────
            new UserPermissionDefaultTask
            {
                UserPermissionDefaultTaskId = 10,
                TaskName = "dashboard",
                DisplayName = "Dashboard",
                Description = "View dashboard statistics and summary data",
                IsActive = true,
                SortOrder = 50,
                Category = "Dashboard"
            }
        );




    }
}
