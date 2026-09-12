using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class AddSensorReadingAggregates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Enable compression on the hypertable
            migrationBuilder.Sql("""
                ALTER TABLE sensor_readings SET (
                    timescaledb.compress,
                    timescaledb.compress_segmentby = 'sensor_id, sensor_type',
                    timescaledb.compress_orderby = 'timestamp DESC'
                );
                """);

            migrationBuilder.Sql("""
                SELECT add_compression_policy('sensor_readings', INTERVAL '2 days');
                """);

            // 2. Continuous aggregate: 5-minute buckets
            migrationBuilder.Sql("""
                CREATE MATERIALIZED VIEW sensor_readings_5min
                WITH (timescaledb.continuous) AS
                SELECT
                    time_bucket('5 minutes', timestamp) AS bucket,
                    sensor_id,
                    sensor_type,
                    AVG(value)   AS avg_value,
                    MIN(value)   AS min_value,
                    MAX(value)   AS max_value,
                    COUNT(*)     AS sample_count
                FROM sensor_readings
                GROUP BY bucket, sensor_id, sensor_type
                WITH NO DATA;
                """);

            migrationBuilder.Sql("""
                SELECT add_continuous_aggregate_policy('sensor_readings_5min',
                    start_offset  => INTERVAL '1 hour',
                    end_offset    => INTERVAL '5 minutes',
                    schedule_interval => INTERVAL '5 minutes');
                """);

            // 3. Continuous aggregate: 1-hour buckets (built on top of 5-min)
            migrationBuilder.Sql("""
                CREATE MATERIALIZED VIEW sensor_readings_1h
                WITH (timescaledb.continuous) AS
                SELECT
                    time_bucket('1 hour', bucket) AS bucket,
                    sensor_id,
                    sensor_type,
                    AVG(avg_value)     AS avg_value,
                    MIN(min_value)     AS min_value,
                    MAX(max_value)     AS max_value,
                    SUM(sample_count)  AS sample_count
                FROM sensor_readings_5min
                GROUP BY time_bucket('1 hour', bucket), sensor_id, sensor_type
                WITH NO DATA;
                """);

            migrationBuilder.Sql("""
                SELECT add_continuous_aggregate_policy('sensor_readings_1h',
                    start_offset  => INTERVAL '4 hours',
                    end_offset    => INTERVAL '1 hour',
                    schedule_interval => INTERVAL '1 hour');
                """);

            // 4. Retention: delete raw data older than 7 days
            migrationBuilder.Sql("""
                SELECT add_retention_policy('sensor_readings', INTERVAL '7 days');
                """);

            // 5. Retention: delete 5-min data older than 6 months
            migrationBuilder.Sql("""
                SELECT add_retention_policy('sensor_readings_5min', INTERVAL '6 months');
                """);

            // Enable real-time aggregation so queries include unmaterialized
            // data from the raw hypertable alongside materialized results.
            // WITH NO DATA sets materialized_only = true; override it here.
            migrationBuilder.Sql("""
                ALTER MATERIALIZED VIEW sensor_readings_5min SET (timescaledb.materialized_only = false);
                """);

            migrationBuilder.Sql("""
                ALTER MATERIALIZED VIEW sensor_readings_1h SET (timescaledb.materialized_only = false);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("SELECT remove_retention_policy('sensor_readings_5min', if_exists => true);");
            migrationBuilder.Sql("SELECT remove_retention_policy('sensor_readings', if_exists => true);");
            migrationBuilder.Sql("SELECT remove_continuous_aggregate_policy('sensor_readings_1h', if_not_exists => true);");
            migrationBuilder.Sql("SELECT remove_continuous_aggregate_policy('sensor_readings_5min', if_not_exists => true);");
            migrationBuilder.Sql("DROP MATERIALIZED VIEW IF EXISTS sensor_readings_1h;");
            migrationBuilder.Sql("DROP MATERIALIZED VIEW IF EXISTS sensor_readings_5min;");
            migrationBuilder.Sql("SELECT remove_compression_policy('sensor_readings', if_exists => true);");
            migrationBuilder.Sql("ALTER TABLE sensor_readings SET (timescaledb.compress = false);");
        }
    }
}
