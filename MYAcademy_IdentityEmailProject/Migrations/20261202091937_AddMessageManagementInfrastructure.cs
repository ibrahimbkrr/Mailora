using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmailProject.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageManagementInfrastructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Mevcut kategori ilişkisini kaldır
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages");

            // Mesaj oluşturulma tarihi
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "Messages",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(
                    1, 1, 1, 0, 0, 0, 0,
                    DateTimeKind.Unspecified));

            // İletilen mesaj ilişkisi
            migrationBuilder.AddColumn<int>(
                name: "ForwardedMessageId",
                table: "Messages",
                type: "int",
                nullable: true);

            // Alıcı kullanıcı ilişkisi
            migrationBuilder.AddColumn<string>(
                name: "ReceiverId",
                table: "Messages",
                type: "nvarchar(450)",
                nullable: true);

            // Yanıtlanan mesaj ilişkisi
            migrationBuilder.AddColumn<int>(
                name: "ReplyToMessageId",
                table: "Messages",
                type: "int",
                nullable: true);

            // Gönderen kullanıcı ilişkisi
            migrationBuilder.AddColumn<string>(
                name: "SenderId",
                table: "Messages",
                type: "nvarchar(450)",
                nullable: true);

            // Mesaj durumu
            // Draft = 0, Sent = 1
            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Messages",
                type: "int",
                nullable: false,
                defaultValue: 1);

            // Mesaj güncellenme tarihi
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedDate",
                table: "Messages",
                type: "datetime2",
                nullable: true);

            // Kategori adı uzunluk sınırı
            migrationBuilder.AlterColumn<string>(
                name: "CategoryName",
                table: "Categories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // E-posta doğrulama kodu geçerlilik tarihi
            migrationBuilder.AddColumn<DateTime>(
                name: "ValidCodeExpireDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            // ==========================================
            // MESSAGE USER STATES TABLOSU
            // ==========================================

            migrationBuilder.CreateTable(
                name: "MessageUserStates",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    MessageId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    UserId = table.Column<string>(
                        type: "nvarchar(450)",
                        nullable: false),

                    IsRead = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    IsFavorite = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    IsDeleted = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    IsPermanentlyDeleted = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    DeletedDate = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_MessageUserStates",
                        x => x.Id);

                    table.ForeignKey(
                        name: "FK_MessageUserStates_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);

                    table.ForeignKey(
                        name: "FK_MessageUserStates_Messages_MessageId",
                        column: x => x.MessageId,
                        principalTable: "Messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // ==========================================
            // INDEX YAPILANDIRMALARI
            // ==========================================

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ForwardedMessageId",
                table: "Messages",
                column: "ForwardedMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReceiverId_SentDate",
                table: "Messages",
                columns: new[] { "ReceiverId", "SentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReplyToMessageId",
                table: "Messages",
                column: "ReplyToMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderId_SentDate",
                table: "Messages",
                columns: new[] { "SenderId", "SentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MessageUserStates_MessageId_UserId",
                table: "MessageUserStates",
                columns: new[] { "MessageId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessageUserStates_UserId",
                table: "MessageUserStates",
                column: "UserId");

            // ==========================================
            // FOREIGN KEY YAPILANDIRMALARI
            // ==========================================

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_AspNetUsers_ReceiverId",
                table: "Messages",
                column: "ReceiverId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_AspNetUsers_SenderId",
                table: "Messages",
                column: "SenderId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Messages_ForwardedMessageId",
                table: "Messages",
                column: "ForwardedMessageId",
                principalTable: "Messages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Messages_ReplyToMessageId",
                table: "Messages",
                column: "ReplyToMessageId",
                principalTable: "Messages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // ==========================================
            // MEVCUT VERİLERİN YENİ YAPIYA TAŞINMASI
            // ==========================================

            // 1. Mevcut mesajların oluşturulma tarihlerini aktar
            migrationBuilder.Sql(@"
                UPDATE Messages
                SET CreatedDate = SentDate;
            ");

            // 2. Mevcut mesajların gönderen kullanıcılarını eşleştir
            migrationBuilder.Sql(@"
                UPDATE m
                SET m.SenderId = u.Id
                FROM Messages AS m
                INNER JOIN AspNetUsers AS u
                    ON UPPER(LTRIM(RTRIM(m.SenderEmail)))
                        = u.NormalizedEmail
                WHERE m.SenderId IS NULL
                    AND u.NormalizedEmail IS NOT NULL
                    AND u.NormalizedEmail <> ''
                    AND u.NormalizedEmail IN
                    (
                        SELECT NormalizedEmail
                        FROM AspNetUsers
                        WHERE NormalizedEmail IS NOT NULL
                        GROUP BY NormalizedEmail
                        HAVING COUNT(*) = 1
                    );
            ");

            // 3. Mevcut mesajların alıcı kullanıcılarını eşleştir
            migrationBuilder.Sql(@"
                UPDATE m
                SET m.ReceiverId = u.Id
                FROM Messages AS m
                INNER JOIN AspNetUsers AS u
                    ON UPPER(LTRIM(RTRIM(m.ReceiverEmail)))
                        = u.NormalizedEmail
                WHERE m.ReceiverId IS NULL
                    AND u.NormalizedEmail IS NOT NULL
                    AND u.NormalizedEmail <> ''
                    AND u.NormalizedEmail IN
                    (
                        SELECT NormalizedEmail
                        FROM AspNetUsers
                        WHERE NormalizedEmail IS NOT NULL
                        GROUP BY NormalizedEmail
                        HAVING COUNT(*) = 1
                    );
            ");

            // 4. Gönderen kullanıcılara ait mesaj durumlarını oluştur
            migrationBuilder.Sql(@"
                INSERT INTO MessageUserStates
                (
                    MessageId,
                    UserId,
                    IsRead,
                    IsFavorite,
                    IsDeleted,
                    IsPermanentlyDeleted,
                    DeletedDate
                )
                SELECT
                    m.Id,
                    m.SenderId,
                    1,
                    0,
                    0,
                    0,
                    NULL
                FROM Messages AS m
                WHERE m.SenderId IS NOT NULL
                    AND NOT EXISTS
                    (
                        SELECT 1
                        FROM MessageUserStates AS s
                        WHERE s.MessageId = m.Id
                            AND s.UserId = m.SenderId
                    );
            ");

            // 5. Alıcı kullanıcılara ait mesaj durumlarını oluştur
            migrationBuilder.Sql(@"
                INSERT INTO MessageUserStates
                (
                    MessageId,
                    UserId,
                    IsRead,
                    IsFavorite,
                    IsDeleted,
                    IsPermanentlyDeleted,
                    DeletedDate
                )
                SELECT
                    m.Id,
                    m.ReceiverId,
                    m.IsRead,
                    m.IsFavorite,
                    0,
                    0,
                    NULL
                FROM Messages AS m
                WHERE m.ReceiverId IS NOT NULL
                    AND NOT EXISTS
                    (
                        SELECT 1
                        FROM MessageUserStates AS s
                        WHERE s.MessageId = m.Id
                            AND s.UserId = m.ReceiverId
                    );
            ");

            // 6. Kendisine mesaj gönderen kullanıcıların
            // mevcut okunma ve yıldızlanma durumlarını koru
            migrationBuilder.Sql(@"
                UPDATE s
                SET
                    s.IsRead = m.IsRead,
                    s.IsFavorite = m.IsFavorite
                FROM MessageUserStates AS s
                INNER JOIN Messages AS m
                    ON s.MessageId = m.Id
                WHERE m.SenderId = m.ReceiverId
                    AND s.UserId = m.ReceiverId;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ==========================================
            // FOREIGN KEY İLİŞKİLERİNİ KALDIR
            // ==========================================

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_AspNetUsers_ReceiverId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_AspNetUsers_SenderId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Messages_ForwardedMessageId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Messages_ReplyToMessageId",
                table: "Messages");

            // ==========================================
            // MESSAGE USER STATES TABLOSUNU KALDIR
            // ==========================================

            migrationBuilder.DropTable(
                name: "MessageUserStates");

            // ==========================================
            // INDEX YAPILANDIRMALARINI KALDIR
            // ==========================================

            migrationBuilder.DropIndex(
                name: "IX_Messages_ForwardedMessageId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ReceiverId_SentDate",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ReplyToMessageId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderId_SentDate",
                table: "Messages");

            // ==========================================
            // YENİ SÜTUNLARI KALDIR
            // ==========================================

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ForwardedMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReceiverId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReplyToMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "SenderId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "UpdatedDate",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ValidCodeExpireDate",
                table: "AspNetUsers");

            // Kategori adını önceki veri tipine döndür
            migrationBuilder.AlterColumn<string>(
                name: "CategoryName",
                table: "Categories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            // Önceki kategori ilişkisini geri oluştur
            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}