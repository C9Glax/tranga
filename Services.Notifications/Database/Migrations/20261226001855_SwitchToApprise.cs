using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Notifications.Database.Migrations
{
    /// <inheritdoc />
    public partial class SwitchToApprise : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Saved service URLs were written for Naprise. Apprise wants telegram://{token}/{chat} instead of
            // telegram://{token}@{chat}, and calls the Discord bot name "botname".
            migrationBuilder.Sql("""
                UPDATE "NotificationExtensions"
                SET "ServiceUrl" = regexp_replace("ServiceUrl", '^telegram://([^@]+)@@?([^?]+)', 'tgram://\1/\2')
                WHERE "ServiceUrl" LIKE 'telegram://%';
                """);
            migrationBuilder.Sql("""
                UPDATE "NotificationExtensions"
                SET "ServiceUrl" = replace("ServiceUrl", '?username=', '?botname=')
                WHERE "ServiceUrl" LIKE 'discord://%';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "NotificationExtensions"
                SET "ServiceUrl" = regexp_replace("ServiceUrl", '^tgram://([^/]+)/([^?]+)', 'telegram://\1@\2')
                WHERE "ServiceUrl" LIKE 'tgram://%';
                """);
            migrationBuilder.Sql("""
                UPDATE "NotificationExtensions"
                SET "ServiceUrl" = replace("ServiceUrl", '?botname=', '?username=')
                WHERE "ServiceUrl" LIKE 'discord://%';
                """);
        }
    }
}
