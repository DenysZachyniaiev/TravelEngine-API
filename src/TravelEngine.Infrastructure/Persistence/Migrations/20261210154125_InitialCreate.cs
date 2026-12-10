using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelEngine.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "places",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    latitude = table.Column<double>(type: "double precision", nullable: false),
                    longitude = table.Column<double>(type: "double precision", nullable: false),
                    country_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_places", x => x.id);
                    table.CheckConstraint("ck_places_country_code", "country_code COLLATE \"C\" ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_places_latitude", "latitude BETWEEN -90 AND 90");
                    table.CheckConstraint("ck_places_longitude", "longitude BETWEEN -180 AND 180");
                    table.CheckConstraint("ck_places_name", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    concurrency_stamp = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trips", x => x.id);
                    table.CheckConstraint("ck_trips_date_range", "end_date >= start_date");
                    table.CheckConstraint("ck_trips_name", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "trip_points",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    place_id = table.Column<Guid>(type: "uuid", nullable: false),
                    point_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trip_points", x => x.id);
                    table.CheckConstraint("ck_trip_points_order", "point_order >= 0");
                    table.ForeignKey(
                        name: "fk_trip_points_places",
                        column: x => x.place_id,
                        principalTable: "places",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_trip_points_trips",
                        column: x => x.trip_id,
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "trip_segments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    end_point_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transport_type = table.Column<int>(type: "integer", nullable: false),
                    distance_meters = table.Column<double>(type: "double precision", nullable: true),
                    route_geometry = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trip_segments", x => x.id);
                    table.CheckConstraint("ck_trip_segments_distance", "distance_meters >= 0 AND distance_meters < 'Infinity'::double precision");
                    table.CheckConstraint("ck_trip_segments_endpoints", "start_point_id <> end_point_id");
                    table.CheckConstraint("ck_trip_segments_route_geometry", "route_geometry IS NULL OR (distance_meters IS NOT NULL AND length(btrim(route_geometry)) > 0)");
                    table.CheckConstraint("ck_trip_segments_transport_type", "transport_type BETWEEN 1 AND 8");
                    table.ForeignKey(
                        name: "fk_trip_segments_end_points",
                        column: x => x.end_point_id,
                        principalTable: "trip_points",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_trip_segments_start_points",
                        column: x => x.start_point_id,
                        principalTable: "trip_points",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_trip_segments_trips",
                        column: x => x.trip_id,
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_places_user_id",
                table: "places",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_trip_points_place_id",
                table: "trip_points",
                column: "place_id");

            migrationBuilder.CreateIndex(
                name: "ix_trip_points_trip_id_point_order",
                table: "trip_points",
                columns: new[] { "trip_id", "point_order" });

            migrationBuilder.CreateIndex(
                name: "ix_trip_segments_end_point_id",
                table: "trip_segments",
                column: "end_point_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trip_segments_start_point_id",
                table: "trip_segments",
                column: "start_point_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trip_segments_trip_id",
                table: "trip_segments",
                column: "trip_id");

            migrationBuilder.CreateIndex(
                name: "ix_trips_user_id_start_date",
                table: "trips",
                columns: new[] { "user_id", "start_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trip_segments");

            migrationBuilder.DropTable(
                name: "trip_points");

            migrationBuilder.DropTable(
                name: "places");

            migrationBuilder.DropTable(
                name: "trips");
        }
    }
}
