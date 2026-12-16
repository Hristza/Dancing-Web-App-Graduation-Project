using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DancingWebApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class UsersEnrollmentsAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_CourseId",
                table: "Enrollments");

            migrationBuilder.AddColumn<string>(
                name: "Message",
                table: "Enrollments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedOn",
                table: "Enrollments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                table: "Courses",
                type: "datetime2",
                nullable: false,
                // Съществуващите курсове получават текущата дата вместо 01.01.0001.
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId_Status",
                table: "Enrollments",
                columns: new[] { "CourseId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DanceSchools_City",
                table: "DanceSchools",
                column: "City");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseSessions_Time",
                table: "CourseSessions",
                sql: "EndTime > StartTime");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_Capacity",
                table: "Courses",
                sql: "Capacity >= 1 AND Capacity <= 200");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Courses_MonthlyPrice",
                table: "Courses",
                sql: "MonthlyPrice >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_CourseId_Status",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_DanceSchools_City",
                table: "DanceSchools");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseSessions_Time",
                table: "CourseSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_Capacity",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Courses_MonthlyPrice",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "Message",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "StatusChangedOn",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                table: "Courses");

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId",
                table: "Enrollments",
                column: "CourseId");
        }
    }
}
