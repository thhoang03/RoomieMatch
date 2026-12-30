using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoomieMatch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddListingsModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "boarding_houses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    landlord_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    area = table.Column<int>(type: "INTEGER", nullable: false),
                    address_detail = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    distance_to_fpt_km = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                    has_fire_extinguisher = table.Column<bool>(type: "INTEGER", nullable: false),
                    has_second_exit = table.Column<bool>(type: "INTEGER", nullable: false),
                    has_fingerprint_lock = table.Column<bool>(type: "INTEGER", nullable: false),
                    has_safe_ev_charging_area = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_boarding_houses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rooms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    boarding_house_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    room_code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    status = table.Column<int>(type: "INTEGER", nullable: false),
                    is_published_to_marketplace = table.Column<bool>(type: "INTEGER", nullable: false),
                    area_sqm = table.Column<decimal>(type: "TEXT", precision: 8, scale: 2, nullable: false),
                    monthly_rent_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    deposit_amount_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    electricity_rate_per_kwh = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    water_fee_description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    service_fee_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    has_ac = table.Column<bool>(type: "INTEGER", nullable: false),
                    has_water_heater = table.Column<bool>(type: "INTEGER", nullable: false),
                    walkthrough_video_url = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    is_blue_tick_verified = table.Column<bool>(type: "INTEGER", nullable: false),
                    safety_inspected_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    vip_boost_expires_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rooms", x => x.id);
                    table.ForeignKey(
                        name: "FK_rooms_boarding_houses_boarding_house_id",
                        column: x => x.boarding_house_id,
                        principalTable: "boarding_houses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "monthly_bills",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    room_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    billing_year = table.Column<int>(type: "INTEGER", nullable: false),
                    billing_month = table.Column<int>(type: "INTEGER", nullable: false),
                    monthly_rent_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    electric_old = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                    electric_new = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                    electricity_rate_per_kwh = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    electric_cost_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    water_old = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                    water_new = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                    water_rate_per_unit_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    water_cost_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    service_fee_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    total_amount_vnd = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    zalo_message_template = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_monthly_bills", x => x.id);
                    table.ForeignKey(
                        name: "FK_monthly_bills_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "room_media",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    room_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    media_type = table.Column<int>(type: "INTEGER", nullable: false),
                    url = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    original_file_name = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    content_type = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "INTEGER", nullable: false),
                    display_order = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_room_media", x => x.id);
                    table.ForeignKey(
                        name: "FK_room_media_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_boarding_houses_area",
                table: "boarding_houses",
                column: "area");

            migrationBuilder.CreateIndex(
                name: "ix_boarding_houses_landlord_id",
                table: "boarding_houses",
                column: "landlord_id");

            migrationBuilder.CreateIndex(
                name: "ux_monthly_bills_room_period",
                table: "monthly_bills",
                columns: new[] { "room_id", "billing_year", "billing_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_room_media_room_id",
                table: "room_media",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_is_published_to_marketplace",
                table: "rooms",
                column: "is_published_to_marketplace");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_marketplace_filter",
                table: "rooms",
                columns: new[] { "status", "is_published_to_marketplace", "monthly_rent_vnd" });

            migrationBuilder.CreateIndex(
                name: "ix_rooms_monthly_rent_vnd",
                table: "rooms",
                column: "monthly_rent_vnd");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_status",
                table: "rooms",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ux_rooms_boarding_house_id_room_code",
                table: "rooms",
                columns: new[] { "boarding_house_id", "room_code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monthly_bills");

            migrationBuilder.DropTable(
                name: "room_media");

            migrationBuilder.DropTable(
                name: "rooms");

            migrationBuilder.DropTable(
                name: "boarding_houses");
        }
    }
}
