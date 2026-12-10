using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmailProject.Migrations
{
    /// <inheritdoc />
    public partial class AddMailoraEnhancements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "MessageUserStates",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmissionId",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MessageAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MessageId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    StorageName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MessageAttachments_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MessageRecipients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MessageId = table.Column<int>(type: "int", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    DeliveryStatus = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageRecipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MessageRecipients_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MessageRecipients_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MessageId = table.Column<int>(type: "int", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Notifications_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MessageUserStates_UserId_IsArchived_IsDeleted",
                table: "MessageUserStates",
                columns: new[] { "UserId", "IsArchived", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderId_SubmissionId",
                table: "Messages",
                columns: new[] { "SenderId", "SubmissionId" },
                unique: true,
                filter: "[SubmissionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MessageAttachments_MessageId",
                table: "MessageAttachments",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_MessageAttachments_StorageName",
                table: "MessageAttachments",
                column: "StorageName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessageRecipients_MessageId_NormalizedEmail",
                table: "MessageRecipients",
                columns: new[] { "MessageId", "NormalizedEmail" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessageRecipients_UserId",
                table: "MessageRecipients",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_MessageId",
                table: "Notifications",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedDate",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_MessageId",
                table: "Notifications",
                columns: new[] { "UserId", "MessageId" },
                unique: true);

            // Historical enum values verified against MessageRecipient.cs / MessageStatus.cs:
            // RecipientKind: To=0, Cc=1, Bcc=2.
            // DeliveryStatus: Pending=0, Delivered=1, Failed=2, Unknown=3.
            // MessageStatus: Draft=0, Sent=1. Keep these literals frozen in this migration.
            //
            // Only fill messages with NO recipient rows. Never rewrite a modern recipient
            // list, infer CC/BCC, or match a historical external email to a current account.
            // UserId comes exclusively from the existing ReceiverId relationship.
            //
            // This deliberately accepts only simple, printable ASCII single-address values.
            // SQL UPPER with an explicit non-Turkish collation then agrees with Identity's
            // invariant uppercase normalizer for these values (including i -> I).
            // Blank, oversized, non-ASCII or ambiguous values stay in Messages unchanged;
            // the ReceiverId/ReceiverEmail fallbacks still handle those legacy records.
            // This is not a substitute for RecipientService validation when sending a draft.
            migrationBuilder.Sql("""
                ;WITH LegacyRecipients AS
                (
                    SELECT m.[Id] AS [MessageId], m.[Status], u.[Id] AS [UserId],
                           LTRIM(RTRIM(m.[ReceiverEmail])) AS [Email]
                    FROM [Messages] AS m
                    LEFT JOIN [AspNetUsers] AS u ON u.[Id] = m.[ReceiverId]
                    WHERE m.[Status] IN (0, 1)
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM [MessageRecipients] AS r WITH (UPDLOCK, HOLDLOCK)
                          WHERE r.[MessageId] = m.[Id]
                      )
                )
                INSERT INTO [MessageRecipients]
                    ([MessageId], [Email], [NormalizedEmail], [UserId], [Kind], [DeliveryStatus])
                SELECT legacy.[MessageId], legacy.[Email],
                       UPPER(legacy.[Email] COLLATE Latin1_General_100_CI_AS),
                       legacy.[UserId],
                       0, -- To: the old schema has no CC/BCC information.
                       CASE
                           WHEN legacy.[Status] = 0 THEN 0 -- An unsent draft is Pending.
                           WHEN legacy.[Status] = 1
                                AND legacy.[UserId] IS NOT NULL
                                AND EXISTS
                                (
                                    SELECT 1 FROM [MessageUserStates] AS s
                                    WHERE s.[MessageId] = legacy.[MessageId]
                                      AND s.[UserId] = legacy.[UserId]
                                )
                               THEN 1 -- Existing internal recipient copy: Delivered.
                           ELSE 3 -- No historical SMTP receipt (or no internal copy): Unknown.
                       END
                FROM LegacyRecipients AS legacy
                WHERE DATALENGTH(legacy.[Email]) BETWEEN 6 AND 512
                  AND legacy.[Email] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^!-~]%'
                  AND legacy.[Email] LIKE N'%_@_%'
                  AND CHARINDEX(N'@', legacy.[Email], CHARINDEX(N'@', legacy.[Email]) + 1) = 0
                  AND CHARINDEX(N',', legacy.[Email]) = 0
                  AND CHARINDEX(N';', legacy.[Email]) = 0
                  AND CHARINDEX(N'<', legacy.[Email]) = 0
                  AND CHARINDEX(N'>', legacy.[Email]) = 0
                  AND CHARINDEX(N'"', legacy.[Email]) = 0
                  AND CHARINDEX(N'(', legacy.[Email]) = 0
                  AND CHARINDEX(N')', legacy.[Email]) = 0
                  AND CHARINDEX(N':', legacy.[Email]) = 0
                  AND CHARINDEX(N'\', legacy.[Email]) = 0
                  AND CHARINDEX(N'[', legacy.[Email]) = 0
                  AND CHARINDEX(N']', legacy.[Email]) = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessageAttachments");

            migrationBuilder.DropTable(
                name: "MessageRecipients");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_MessageUserStates_UserId_IsArchived_IsDeleted",
                table: "MessageUserStates");

            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderId_SubmissionId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "MessageUserStates");

            migrationBuilder.DropColumn(
                name: "SubmissionId",
                table: "Messages");
        }
    }
}
