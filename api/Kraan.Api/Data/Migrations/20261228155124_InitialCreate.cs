using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kraan.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Suburbs",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Lat = table.Column<double>(type: "float", nullable: false),
                    Lng = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suburbs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SuburbId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DeviceHash = table.Column<string>(type: "char(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reports_Suburbs_SuburbId",
                        column: x => x.SuburbId,
                        principalTable: "Suburbs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Suburbs",
                columns: new[] { "Id", "City", "Lat", "Lng", "Name" },
                values: new object[,]
                {
                    { "alexandra", "jhb", -26.103000000000002, 28.096, "Alexandra" },
                    { "athlone", "cpt", -33.963999999999999, 18.504999999999999, "Athlone" },
                    { "auckland-park", "jhb", -26.183700000000002, 28.003499999999999, "Auckland Park" },
                    { "bellville", "cpt", -33.899999999999999, 18.629000000000001, "Bellville" },
                    { "berea", "jhb", -26.183, 28.052, "Berea" },
                    { "bez-valley", "jhb", -26.187000000000001, 28.088000000000001, "Bezuidenhout Valley" },
                    { "brixton", "jhb", -26.192, 28.0, "Brixton" },
                    { "claremont", "cpt", -33.984000000000002, 18.465, "Claremont" },
                    { "coronationville", "jhb", -26.183, 27.974, "Coronationville" },
                    { "durbanville", "cpt", -33.832000000000001, 18.649999999999999, "Durbanville" },
                    { "emmarentia", "jhb", -26.159199999999998, 28.0108, "Emmarentia" },
                    { "fourways", "jhb", -26.018000000000001, 28.009, "Fourways" },
                    { "goodwood", "cpt", -33.909999999999997, 18.550000000000001, "Goodwood" },
                    { "greymont", "jhb", -26.164000000000001, 27.969000000000001, "Greymont" },
                    { "gugulethu", "cpt", -33.979999999999997, 18.57, "Gugulethu" },
                    { "kensington", "jhb", -26.193000000000001, 28.103999999999999, "Kensington" },
                    { "khayelitsha", "cpt", -34.039999999999999, 18.677, "Khayelitsha" },
                    { "kuils-river", "cpt", -33.93, 18.68, "Kuils River" },
                    { "linden", "jhb", -26.138999999999999, 27.992999999999999, "Linden" },
                    { "melville", "jhb", -26.175699999999999, 28.008099999999999, "Melville" },
                    { "midrand", "jhb", -25.998999999999999, 28.126000000000001, "Midrand" },
                    { "mitchells-plain", "cpt", -34.045000000000002, 18.617999999999999, "Mitchells Plain" },
                    { "newlands-jhb", "jhb", -26.172000000000001, 27.960000000000001, "Newlands" },
                    { "northcliff", "jhb", -26.145, 27.969999999999999, "Northcliff" },
                    { "observatory", "cpt", -33.938000000000002, 18.472000000000001, "Observatory" },
                    { "orlando-west", "jhb", -26.234999999999999, 27.91, "Orlando West" },
                    { "parkhurst", "jhb", -26.138000000000002, 28.018000000000001, "Parkhurst" },
                    { "parow", "cpt", -33.899999999999999, 18.59, "Parow" },
                    { "pimville", "jhb", -26.268000000000001, 27.899999999999999, "Pimville" },
                    { "randburg", "jhb", -26.094000000000001, 28.001000000000001, "Randburg" },
                    { "rosebank", "jhb", -26.146000000000001, 28.042999999999999, "Rosebank" },
                    { "sandton", "jhb", -26.106999999999999, 28.056000000000001, "Sandton" },
                    { "sea-point", "cpt", -33.914999999999999, 18.387, "Sea Point" },
                    { "woodstock", "cpt", -33.927999999999997, 18.446999999999999, "Woodstock" },
                    { "yeoville", "jhb", -26.181999999999999, 28.059999999999999, "Yeoville" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_SuburbId_At",
                table: "Reports",
                columns: new[] { "SuburbId", "At" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reports");

            migrationBuilder.DropTable(
                name: "Suburbs");
        }
    }
}
