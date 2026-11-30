using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cybereyes.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fase32PoliticasRecursos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "ClientId",
                table: "config_policy_files",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "ClientId",
                table: "config_policies",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<bool>(
                name: "AlertOnFailure",
                table: "config_policies",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Chassis",
                table: "config_policies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "all");

            migrationBuilder.AddColumn<string>(
                name: "Exceptions",
                table: "config_policies",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "config_policies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "enforce");

            migrationBuilder.AddColumn<string>(
                name: "OsFilter",
                table: "config_policies",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "all");

            migrationBuilder.AddColumn<string>(
                name: "UserFilter",
                table: "config_policies",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<string>(
                name: "Window",
                table: "config_policies",
                type: "jsonb",
                nullable: true);

            // Exceções antigas (lista de maquinas) viram o formato novo, sem prazo; politicas existentes continuam aplicando.
            migrationBuilder.Sql("""
                UPDATE config_policies SET "Exceptions" = (
                    SELECT jsonb_agg(jsonb_build_object('agentId', x, 'until', NULL, 'reason', NULL)) FROM unnest("ExcludedAgentIds") AS x)
                WHERE cardinality("ExcludedAgentIds") > 0;
                """);

            migrationBuilder.DropColumn(
                name: "ExcludedAgentIds",
                table: "config_policies");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Politicas e imagens globais nao existem na versao anterior.
            migrationBuilder.Sql("""DELETE FROM config_policies WHERE "ClientId" IS NULL; DELETE FROM config_policy_files WHERE "ClientId" IS NULL;""");

            migrationBuilder.DropColumn(
                name: "AlertOnFailure",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "Chassis",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "Exceptions",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "OsFilter",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "UserFilter",
                table: "config_policies");

            migrationBuilder.DropColumn(
                name: "Window",
                table: "config_policies");

            migrationBuilder.AlterColumn<int>(
                name: "ClientId",
                table: "config_policy_files",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ClientId",
                table: "config_policies",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<List<int>>(
                name: "ExcludedAgentIds",
                table: "config_policies",
                type: "integer[]",
                nullable: false);
        }
    }
}
