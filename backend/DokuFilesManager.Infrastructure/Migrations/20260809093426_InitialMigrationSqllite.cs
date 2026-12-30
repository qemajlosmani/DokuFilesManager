using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DokuFilesManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigrationSqllite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "app_settings",
                columns: table => new
                {
                    key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    value = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    is_editable = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    is_public = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_by_user_id = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_app_settings", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: true),
                    EntityName = table.Column<string>(type: "TEXT", nullable: false),
                    EntityId = table.Column<string>(type: "TEXT", nullable: true),
                    Action = table.Column<string>(type: "TEXT", nullable: false),
                    BeforeJson = table.Column<string>(type: "TEXT", nullable: true),
                    AfterJson = table.Column<string>(type: "TEXT", nullable: true),
                    CorrelationId = table.Column<string>(type: "TEXT", nullable: true),
                    RequestId = table.Column<string>(type: "TEXT", nullable: true),
                    IpAddress = table.Column<string>(type: "TEXT", nullable: true),
                    UserAgent = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PrevHash = table.Column<string>(type: "TEXT", nullable: true),
                    Hash = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    category_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    folder_path = table.Column<string>(type: "TEXT", maxLength: 2500, nullable: false),
                    description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    parent_id = table.Column<int>(type: "INTEGER", nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.category_id);
                    table.ForeignKey(
                        name: "FK_categories_categories_parent_id",
                        column: x => x.parent_id,
                        principalTable: "categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_groups",
                columns: table => new
                {
                    user_group_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_groups", x => x.user_group_id);
                });

            migrationBuilder.CreateTable(
                name: "user_permission_default_tasks",
                columns: table => new
                {
                    user_permission_default_task_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    task_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    display_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    category = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, defaultValue: "General")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_permission_default_tasks", x => x.user_permission_default_task_id);
                });

            migrationBuilder.CreateTable(
                name: "files",
                columns: table => new
                {
                    file_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    original_file_name = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    stored_file_name = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    relative_path = table.Column<string>(type: "TEXT", maxLength: 1500, nullable: false),
                    mime_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    extension = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    file_size_bytes = table.Column<long>(type: "INTEGER", nullable: false),
                    category_id = table.Column<int>(type: "INTEGER", nullable: false),
                    description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    extraction_status = table.Column<string>(type: "varchar(30)", nullable: false, defaultValue: "Pending"),
                    starred = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    from_scanner = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    extraction_error_message = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    extraction_attempt_count = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    extraction_attempted_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    is_deleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    deleted_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_files", x => x.file_id);
                    table.ForeignKey(
                        name: "FK_files_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "category_group_permissions",
                columns: table => new
                {
                    category_group_permission_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    category_id = table.Column<int>(type: "INTEGER", nullable: false),
                    can_read = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_category_group_permissions", x => x.category_group_permission_id);
                    table.ForeignKey(
                        name: "FK_category_group_permissions_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_category_group_permissions_user_groups_user_group_id",
                        column: x => x.user_group_id,
                        principalTable: "user_groups",
                        principalColumn: "user_group_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    display_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    password = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    status = table.Column<string>(type: "varchar", maxLength: 50, nullable: false),
                    user_group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    failed_login_count = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    locked_until = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    mfa_enabled = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    mfa_secret = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_users_user_groups_user_group_id",
                        column: x => x.user_group_id,
                        principalTable: "user_groups",
                        principalColumn: "user_group_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_group_permissions",
                columns: table => new
                {
                    user_group_permission_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    user_permission_default_task_id = table.Column<int>(type: "INTEGER", nullable: false),
                    can_create = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    can_read = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    can_update = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    can_delete = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_group_permissions", x => x.user_group_permission_id);
                    table.ForeignKey(
                        name: "FK_user_group_permissions_user_groups_user_group_id",
                        column: x => x.user_group_id,
                        principalTable: "user_groups",
                        principalColumn: "user_group_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_group_permissions_user_permission_default_tasks_user_permission_default_task_id",
                        column: x => x.user_permission_default_task_id,
                        principalTable: "user_permission_default_tasks",
                        principalColumn: "user_permission_default_task_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "file_contents",
                columns: table => new
                {
                    file_content_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    file_id = table.Column<int>(type: "INTEGER", nullable: false),
                    ExtractedText = table.Column<string>(type: "TEXT", nullable: true),
                    extracted_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    extraction_method = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_file_contents", x => x.file_content_id);
                    table.ForeignKey(
                        name: "FK_file_contents_files_file_id",
                        column: x => x.file_id,
                        principalTable: "files",
                        principalColumn: "file_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "file_tags",
                columns: table => new
                {
                    file_tag_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    file_id = table.Column<int>(type: "INTEGER", nullable: false),
                    tag = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_file_tags", x => x.file_tag_id);
                    table.ForeignKey(
                        name: "FK_file_tags_files_file_id",
                        column: x => x.file_id,
                        principalTable: "files",
                        principalColumn: "file_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    TokenId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Revoked = table.Column<bool>(type: "INTEGER", nullable: false),
                    MetaJson = table.Column<string>(type: "TEXT", maxLength: 600, nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.TokenId);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "verification_tokens",
                columns: table => new
                {
                    TokenId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    Purpose = table.Column<int>(type: "INTEGER", nullable: false),
                    TokenHash = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Revoked = table.Column<bool>(type: "INTEGER", nullable: false),
                    MetaJson = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    created_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    modified_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    modified_by_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    version = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_verification_tokens", x => x.TokenId);
                    table.ForeignKey(
                        name: "FK_verification_tokens_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "key", "description", "is_editable", "updated_at", "updated_by_user_id", "value" },
                values: new object[,]
                {
                    { "email.enabled", "Enable or disable all outgoing email sending.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "true" },
                    { "email.fromAddress", "Sender address used for outgoing emails.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "" },
                    { "email.fromName", "Display name shown as the sender in outgoing emails.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Doku Files Manager" },
                    { "email.password", "SMTP authentication password.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "" },
                    { "email.smtpHost", "SMTP server host for outgoing emails.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "" },
                    { "email.smtpPort", "SMTP server port.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "587" },
                    { "email.username", "SMTP authentication username.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "" },
                    { "email.useSsl", "Use STARTTLS when connecting to the SMTP server.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "true" }
                });

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "key", "description", "is_editable", "is_public", "updated_at", "updated_by_user_id", "value" },
                values: new object[] { "ocr.enabled", "Enable or disable OCR text extraction for images.", true, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "false" });

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "key", "description", "is_editable", "updated_at", "updated_by_user_id", "value" },
                values: new object[] { "ocr.serviceUrl", "URL of the OCR service (e.g. Tesseract sidecar).", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "http://localhost:5100" });

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "key", "description", "is_editable", "is_public", "updated_at", "updated_by_user_id", "value" },
                values: new object[,]
                {
                    { "ocr.supportedExtensions", "Comma-separated list of file extensions that trigger OCR.", true, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "jpg,jpeg,png,tiff,bmp" },
                    { "scanner.enabled", "Enable or disable the local scanner integration.", true, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "false" },
                    { "scanner.serviceUrl", "URL of the local scanner agent service.", true, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "http://localhost:5200" },
                    { "storage.maxFileSizeMb", "Maximum allowed file upload size in megabytes.", true, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "50" }
                });

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "key", "description", "is_editable", "updated_at", "updated_by_user_id", "value" },
                values: new object[] { "storage.rootPath", "Root path of the shared Docker volume used for file storage.", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "" });

            migrationBuilder.InsertData(
                table: "user_groups",
                columns: new[] { "user_group_id", "description", "is_active", "name", "created_at", "created_by_user_id", "modified_at", "modified_by_user_id", "version" },
                values: new object[,]
                {
                    { 1, "Administrators", true, "Administrator", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, 1L },
                    { 2, "Regular Users", true, "User", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, 1L }
                });

            migrationBuilder.InsertData(
                table: "user_permission_default_tasks",
                columns: new[] { "user_permission_default_task_id", "category", "description", "display_name", "is_active", "sort_order", "task_name" },
                values: new object[,]
                {
                    { 1, "Files", "Upload, view, download, rename, move, star, and delete files", "Files", true, 1, "files" },
                    { 2, "Files", "Send files to external recipients via email", "Send File by Email", true, 2, "files.email" },
                    { 3, "Files", "Trigger and retry OCR / text-extraction jobs on files", "Text Extraction / OCR", true, 3, "files.extraction" },
                    { 4, "Categories", "Create, view, update, and delete file categories", "Categories", true, 10, "categories" },
                    { 5, "Categories", "Synchronise categories with the underlying storage provider", "Sync Storage", true, 11, "categories.sync" },
                    { 6, "Users", "Invite, view, update, lock/unlock, and delete user accounts", "Users", true, 20, "users" },
                    { 7, "Permissions", "Create, view, update, and delete permission groups", "Permission Groups", true, 30, "permissions.groups" },
                    { 8, "Permissions", "Read and set per-group permission assignments", "Permission Assignments", true, 31, "permissions.assignments" },
                    { 9, "Settings", "Read and update application-wide configuration settings", "Application Settings", true, 40, "settings" },
                    { 10, "Dashboard", "View dashboard statistics and summary data", "Dashboard", true, 50, "dashboard" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_categories_is_active",
                table: "categories",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_categories_parent_id",
                table: "categories",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_parent_name",
                table: "categories",
                columns: new[] { "parent_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_categories_sort_order",
                table: "categories",
                column: "sort_order");

            migrationBuilder.CreateIndex(
                name: "IX_category_group_permissions_category_id",
                table: "category_group_permissions",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_category_group_permissions_user_group_id",
                table: "category_group_permissions",
                column: "user_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_category_group_permissions_user_group_id_category_id",
                table: "category_group_permissions",
                columns: new[] { "user_group_id", "category_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_file_contents_file_id",
                table: "file_contents",
                column: "file_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_file_tags_file_id_tag",
                table: "file_tags",
                columns: new[] { "file_id", "tag" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_file_tags_tag",
                table: "file_tags",
                column: "tag");

            migrationBuilder.CreateIndex(
                name: "IX_files_category_id",
                table: "files",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_files_extension",
                table: "files",
                column: "extension");

            migrationBuilder.CreateIndex(
                name: "IX_files_extraction_status",
                table: "files",
                column: "extraction_status");

            migrationBuilder.CreateIndex(
                name: "IX_files_is_deleted",
                table: "files",
                column: "is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_files_stored_file_name",
                table: "files",
                column: "stored_file_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId",
                table: "refresh_tokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_user_group_permissions_user_group_id",
                table: "user_group_permissions",
                column: "user_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_group_permissions_user_group_id_user_permission_default_task_id",
                table: "user_group_permissions",
                columns: new[] { "user_group_id", "user_permission_default_task_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_group_permissions_user_permission_default_task_id",
                table: "user_group_permissions",
                column: "user_permission_default_task_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_groups_is_active",
                table: "user_groups",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_user_groups_name",
                table: "user_groups",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_default_tasks_category",
                table: "user_permission_default_tasks",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_default_tasks_is_active",
                table: "user_permission_default_tasks",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_default_tasks_sort_order",
                table: "user_permission_default_tasks",
                column: "sort_order");

            migrationBuilder.CreateIndex(
                name: "IX_user_permission_default_tasks_task_name",
                table: "user_permission_default_tasks",
                column: "task_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_user_group_id",
                table: "users",
                column: "user_group_id");

            migrationBuilder.CreateIndex(
                name: "IX_verification_tokens_UserId",
                table: "verification_tokens",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "app_settings");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "category_group_permissions");

            migrationBuilder.DropTable(
                name: "file_contents");

            migrationBuilder.DropTable(
                name: "file_tags");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "user_group_permissions");

            migrationBuilder.DropTable(
                name: "verification_tokens");

            migrationBuilder.DropTable(
                name: "files");

            migrationBuilder.DropTable(
                name: "user_permission_default_tasks");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "user_groups");
        }
    }
}
