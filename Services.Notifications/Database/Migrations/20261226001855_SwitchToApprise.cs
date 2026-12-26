using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Notifications.Database.Migrations
{
    /// <inheritdoc />
    public partial class SwitchToApprise : Migration
    {
        // Saved service URLs were written for Naprise, these are the places where Apprise spells them differently.
        // Everything else is the same in both. notify.run and OneBot 12 do not exist in Apprise, their URLs are kept as is.
        // Scheme selects the rows, Pattern and Replacement are a Postgres regexp_replace. Applied in this order.
        private static readonly (string Scheme, string Pattern, string Replacement)[] ToApprise =
        [
            ("telegram", @"^telegram://([^@]+)@@?([^?]+)", @"tgram://\1/\2"),
            ("tgram", "([?&])message_thread_id=", @"\1topic="),
            ("tgram", "([?&])disable_notification=", @"\1silent="),
            ("discord", "([?&])username=", @"\1botname="),
            ("apprises?", "([?&])tag=", @"\1tags="),
            ("barks?", "([?&])url=", @"\1click="),
            ("serverchan", "^serverchan://([^@]+)@.*$", @"schan://\1"),
            ("pushplus", "^pushplus://([^@]+)@([^/?]+).*$", @"pushplus://\1?channel=\2"),
            ("onebot11s?", "^onebot11(s?)://([^/?]+)/private/", @"onebot\1://\2/"),
            ("onebot11s?", "^onebot11(s?)://([^/?]+)/group/", @"onebot\1://\2/%23")
        ];

        private static readonly (string Scheme, string Pattern, string Replacement)[] ToNaprise =
        [
            ("onebots?", "^onebot(s?)://([^/?]+)/%23", @"onebot11\1://\2/group/"),
            ("onebots?", "^onebot(s?)://([^/?]+)/([0-9]+)", @"onebot11\1://\2/private/\3"),
            ("pushplus", @"^pushplus://([^@?]+)\?channel=([^&]+).*$", @"pushplus://\1@\2"),
            ("schan", "^schan://([^/?]+).*$", @"serverchan://\1@serverchan"),
            ("barks?", "([?&])click=", @"\1url="),
            ("apprises?", "([?&])tags=", @"\1tag="),
            ("discord", "([?&])botname=", @"\1username="),
            ("tgram", "([?&])silent=", @"\1disable_notification="),
            ("tgram", "([?&])topic=", @"\1message_thread_id="),
            ("tgram", "^tgram://([^/]+)/([^?]+)", @"telegram://\1@\2")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => Rewrite(migrationBuilder, ToApprise);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => Rewrite(migrationBuilder, ToNaprise);

        private static void Rewrite(MigrationBuilder migrationBuilder, (string Scheme, string Pattern, string Replacement)[] rules)
        {
            foreach ((string scheme, string pattern, string replacement) in rules)
                migrationBuilder.Sql($"""
                    UPDATE "NotificationExtensions"
                    SET "ServiceUrl" = regexp_replace("ServiceUrl", '{pattern}', '{replacement}')
                    WHERE "ServiceUrl" ~ '^{scheme}://';
                    """);
        }
    }
}
