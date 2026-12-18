using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoFinalDSW1.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTokenChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TokenChat",
                table: "OrdenesTrabajo",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.AddColumn<Guid>(
                name: "TokenChat",
                table: "Clientes",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateTable(
                name: "MensajesChat",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenTrabajoId = table.Column<int>(type: "int", nullable: false),
                    Emisor = table.Column<int>(type: "int", nullable: false),
                    NombreEmisor = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TipoArchivo = table.Column<int>(type: "int", nullable: false),
                    ArchivoGuardado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ArchivoOriginal = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MensajesChat", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MensajesChat_OrdenesTrabajo_OrdenTrabajoId",
                        column: x => x.OrdenTrabajoId,
                        principalTable: "OrdenesTrabajo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MensajesDirectos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    Emisor = table.Column<int>(type: "int", nullable: false),
                    NombreEmisor = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Leido = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MensajesDirectos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MensajesDirectos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_TokenChat",
                table: "OrdenesTrabajo",
                column: "TokenChat",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TokenChat",
                table: "Clientes",
                column: "TokenChat",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MensajesChat_OrdenTrabajoId_Id",
                table: "MensajesChat",
                columns: new[] { "OrdenTrabajoId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MensajesDirectos_ClienteId_Id",
                table: "MensajesDirectos",
                columns: new[] { "ClienteId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MensajesChat");

            migrationBuilder.DropTable(
                name: "MensajesDirectos");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesTrabajo_TokenChat",
                table: "OrdenesTrabajo");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_TokenChat",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "TokenChat",
                table: "OrdenesTrabajo");

            migrationBuilder.DropColumn(
                name: "TokenChat",
                table: "Clientes");
        }
    }
}
