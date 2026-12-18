using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoFinalDSW1.Migrations
{
    /// <inheritdoc />
    public partial class Chat : Migration
    {
        // Cada paso revisa antes si ya existe (columna, tabla o índice) y, si es así, lo salta.
        // Así la migración funciona aunque la base ya tenga algo del chat de un intento anterior.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH(N'OrdenesTrabajo', N'TokenChat') IS NULL
    ALTER TABLE [OrdenesTrabajo] ADD [TokenChat] uniqueidentifier NOT NULL CONSTRAINT [DF_OrdenesTrabajo_TokenChat] DEFAULT (NEWID());");

            migrationBuilder.Sql(@"
IF COL_LENGTH(N'Clientes', N'TokenChat') IS NULL
    ALTER TABLE [Clientes] ADD [TokenChat] uniqueidentifier NOT NULL CONSTRAINT [DF_Clientes_TokenChat] DEFAULT (NEWID());");

            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[MensajesChat]', N'U') IS NULL
CREATE TABLE [MensajesChat] (
    [Id] int NOT NULL IDENTITY(1,1),
    [OrdenTrabajoId] int NOT NULL,
    [Emisor] int NOT NULL,
    [NombreEmisor] nvarchar(80) NOT NULL,
    [Texto] nvarchar(1000) NULL,
    [TipoArchivo] int NOT NULL,
    [ArchivoGuardado] nvarchar(100) NULL,
    [ArchivoOriginal] nvarchar(150) NULL,
    [Fecha] datetime2 NOT NULL,
    CONSTRAINT [PK_MensajesChat] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MensajesChat_OrdenesTrabajo_OrdenTrabajoId] FOREIGN KEY ([OrdenTrabajoId]) REFERENCES [OrdenesTrabajo] ([Id]) ON DELETE CASCADE
);");

            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[MensajesDirectos]', N'U') IS NULL
CREATE TABLE [MensajesDirectos] (
    [Id] int NOT NULL IDENTITY(1,1),
    [ClienteId] int NOT NULL,
    [Emisor] int NOT NULL,
    [NombreEmisor] nvarchar(80) NOT NULL,
    [Texto] nvarchar(1000) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Leido] bit NOT NULL,
    CONSTRAINT [PK_MensajesDirectos] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MensajesDirectos_Clientes_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [Clientes] ([Id]) ON DELETE CASCADE
);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrdenesTrabajo_TokenChat' AND object_id = OBJECT_ID(N'[OrdenesTrabajo]'))
    CREATE UNIQUE INDEX [IX_OrdenesTrabajo_TokenChat] ON [OrdenesTrabajo] ([TokenChat]);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Clientes_TokenChat' AND object_id = OBJECT_ID(N'[Clientes]'))
    CREATE UNIQUE INDEX [IX_Clientes_TokenChat] ON [Clientes] ([TokenChat]);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MensajesChat_OrdenTrabajoId_Id' AND object_id = OBJECT_ID(N'[MensajesChat]'))
    CREATE INDEX [IX_MensajesChat_OrdenTrabajoId_Id] ON [MensajesChat] ([OrdenTrabajoId], [Id]);");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MensajesDirectos_ClienteId_Id' AND object_id = OBJECT_ID(N'[MensajesDirectos]'))
    CREATE INDEX [IX_MensajesDirectos_ClienteId_Id] ON [MensajesDirectos] ([ClienteId], [Id]);");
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
