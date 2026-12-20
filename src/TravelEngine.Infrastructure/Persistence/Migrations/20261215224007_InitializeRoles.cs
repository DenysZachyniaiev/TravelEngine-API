using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelEngine.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitializeRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "AspNetRoles"
                    ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
                VALUES
                    ('bfb1aa51-a3ae-45c7-8eba-5565edffbb01', 'User', 'USER',
                     'f09b81ce-152a-410c-abe2-5565edffbb01'),
                    ('bfb1aa51-a3ae-45c7-8eba-5565edffbb02', 'Admin', 'ADMIN',
                     'f09b81ce-152a-410c-abe2-5565edffbb02');

                INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                SELECT "Id", 'bfb1aa51-a3ae-45c7-8eba-5565edffbb01'::uuid
                FROM "AspNetUsers";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "AspNetRoles"
                WHERE "Id" IN (
                    'bfb1aa51-a3ae-45c7-8eba-5565edffbb01',
                    'bfb1aa51-a3ae-45c7-8eba-5565edffbb02'
                );
                """);
        }
    }
}
