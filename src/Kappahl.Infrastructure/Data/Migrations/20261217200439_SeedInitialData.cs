using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kappahl.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedInitialData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "IsActive", "Name" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), true, "Överdelar" },
                    { new Guid("20000000-0000-0000-0000-000000000002"), true, "Byxor" },
                    { new Guid("20000000-0000-0000-0000-000000000003"), true, "Klänningar och kjolar" },
                    { new Guid("20000000-0000-0000-0000-000000000004"), true, "Ytterplagg" },
                    { new Guid("20000000-0000-0000-0000-000000000005"), true, "Barnplagg" }
                });

            migrationBuilder.InsertData(
                table: "Stores",
                columns: new[] { "Id", "IsActive", "Name", "StoreNumber" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), true, "Demo Nord", "001" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), true, "Demo Syd", "002" }
                });

            migrationBuilder.InsertData(
                table: "PriceRules",
                columns: new[] { "Id", "BasePrice", "CategoryId", "EffectiveFrom", "FactorA", "FactorB", "FactorC" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), 80m, new Guid("20000000-0000-0000-0000-000000000001"), new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.0m, 0.7m, 0.4m },
                    { new Guid("30000000-0000-0000-0000-000000000002"), 120m, new Guid("20000000-0000-0000-0000-000000000002"), new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.0m, 0.7m, 0.4m },
                    { new Guid("30000000-0000-0000-0000-000000000003"), 150m, new Guid("20000000-0000-0000-0000-000000000003"), new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.0m, 0.7m, 0.4m },
                    { new Guid("30000000-0000-0000-0000-000000000004"), 300m, new Guid("20000000-0000-0000-0000-000000000004"), new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.0m, 0.7m, 0.4m },
                    { new Guid("30000000-0000-0000-0000-000000000005"), 60m, new Guid("20000000-0000-0000-0000-000000000005"), new DateTime(2020, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1.0m, 0.7m, 0.4m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                table: "PriceRules",
                keyColumn: "Id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                table: "Stores",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Stores",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000005"));
        }
    }
}
