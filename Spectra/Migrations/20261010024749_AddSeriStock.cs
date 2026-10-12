using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Spectra.Migrations
{
    public partial class AddSeriStock : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Spectra_SeriStock",
                columns: table => new
                {
                    Id = table.Column<int>(nullable: false)
                        .Annotation("SqlServer:ValueGenerationStrategy", SqlServerValueGenerationStrategy.IdentityColumn),
                    ProductSeri = table.Column<string>(nullable: false),
                    ProductId = table.Column<int>(nullable: false),
                    ImportDate = table.Column<DateTime>(nullable: false),
                    BatchNote = table.Column<string>(nullable: true),
                    CreatedDate = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Spectra_SeriStock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Spectra_SeriStock_Spectra_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Spectra_Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Spectra_SeriStock_ProductId",
                table: "Spectra_SeriStock",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Spectra_SeriStock_ProductSeri",
                table: "Spectra_SeriStock",
                column: "ProductSeri",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Spectra_SeriStock");
        }
    }
}
