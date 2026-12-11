using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Aklena.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cuisines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameAr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MealDbArea = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cuisines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dishes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NameEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescriptionAr = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DescriptionEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InstructionsAr = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InstructionsEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CuisineId = table.Column<int>(type: "int", nullable: false),
                    VideoUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    PrepMinutes = table.Column<int>(type: "int", nullable: true),
                    Effort = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SearchText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dishes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dishes_Cuisines_CuisineId",
                        column: x => x.CuisineId,
                        principalTable: "Cuisines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Cuisines",
                columns: new[] { "Id", "MealDbArea", "NameAr", "NameEn", "Region" },
                values: new object[,]
                {
                    { 1, "Afghanistan", "أفغانستان", "Afghanistan", "Asian" },
                    { 2, "Albania", "ألبانيا", "Albania", "European" },
                    { 3, "Algeria", "الجزائر", "Algeria", "African" },
                    { 4, "Andorra", "أندورا", "Andorra", "European" },
                    { 5, "Angola", "أنجولا", "Angola", "African" },
                    { 6, "Antigua and Barbuda", "أنتيجوا وبربودا", "Antigua and Barbuda", "LatinAmerican" },
                    { 7, "Argentina", "الأرجنتين", "Argentina", "LatinAmerican" },
                    { 8, "Armenia", "أرمينيا", "Armenia", "Asian" },
                    { 9, "Aruba", "أروبا", "Aruba", "LatinAmerican" },
                    { 10, "Australia", "أستراليا", "Australia", "Other" },
                    { 11, "Austria", "النمسا", "Austria", "European" },
                    { 12, "Azerbaijan", "أذربيجان", "Azerbaijan", "Asian" },
                    { 13, "Bahamas", "جزر البهاما", "Bahamas", "LatinAmerican" },
                    { 14, "Bahrain", "البحرين", "Bahrain", "MiddleEastern" },
                    { 15, "Bangladesh", "بنجلاديش", "Bangladesh", "Asian" },
                    { 16, "Barbados", "بربادوس", "Barbados", "LatinAmerican" },
                    { 17, "Belarus", "بيلاروسيا", "Belarus", "European" },
                    { 18, "Belgium", "بلجيكا", "Belgium", "European" },
                    { 19, "Belize", "بليز", "Belize", "LatinAmerican" },
                    { 20, "Benin", "بنين", "Benin", "African" },
                    { 21, "Bermuda", "برمودا", "Bermuda", "American" },
                    { 22, "Bhutan", "بوتان", "Bhutan", "Asian" },
                    { 23, "Bolivia", "بوليفيا", "Bolivia", "LatinAmerican" },
                    { 24, "Bosnia and Herzegovina", "البوسنة والهرسك", "Bosnia and Herzegovina", "European" },
                    { 25, "Botswana", "بوتسوانا", "Botswana", "African" },
                    { 26, "Brazil", "البرازيل", "Brazil", "LatinAmerican" },
                    { 27, "Brunei", "بروناي", "Brunei", "Asian" },
                    { 28, "Bulgaria", "بلغاريا", "Bulgaria", "European" },
                    { 29, "Burkina Faso", "بوركينا فاسو", "Burkina Faso", "African" },
                    { 30, "Burundi", "بوروندي", "Burundi", "African" },
                    { 31, "Cambodia", "كمبوديا", "Cambodia", "Asian" },
                    { 32, "Cameroon", "الكاميرون", "Cameroon", "African" },
                    { 33, "Canada", "كندا", "Canada", "American" },
                    { 34, "Cape Verde", "الرأس الأخضر", "Cape Verde", "African" },
                    { 35, "Cayman Islands", "جزر كايمان", "Cayman Islands", "LatinAmerican" },
                    { 36, "Central African Republic", "جمهورية أفريقيا الوسطى", "Central African Republic", "African" },
                    { 37, "Chad", "تشاد", "Chad", "African" },
                    { 38, "Chile", "تشيلي", "Chile", "LatinAmerican" },
                    { 39, "China", "الصين", "China", "Asian" },
                    { 40, "Colombia", "كولومبيا", "Colombia", "LatinAmerican" },
                    { 41, "Costa Rica", "كوستاريكا", "Costa Rica", "LatinAmerican" },
                    { 42, "Croatia", "كرواتيا", "Croatia", "European" },
                    { 43, "Cuba", "كوبا", "Cuba", "LatinAmerican" },
                    { 44, "Cyprus", "قبرص", "Cyprus", "European" },
                    { 45, "Czechia", "التشيك", "Czechia", "European" },
                    { 46, "Denmark", "الدنمارك", "Denmark", "European" },
                    { 47, "Djibouti", "جيبوتي", "Djibouti", "African" },
                    { 48, "Dominica", "دومينيكا", "Dominica", "LatinAmerican" },
                    { 49, "Dominican Republic", "جمهورية الدومينيكان", "Dominican Republic", "LatinAmerican" },
                    { 50, "DR Congo", "الكونغو الديمقراطية", "DR Congo", "African" },
                    { 51, "Ecuador", "الإكوادور", "Ecuador", "LatinAmerican" },
                    { 52, "Egypt", "مصر", "Egypt", "MiddleEastern" },
                    { 53, "El Salvador", "السلفادور", "El Salvador", "LatinAmerican" },
                    { 54, "Equatorial Guinea", "غينيا الاستوائية", "Equatorial Guinea", "African" },
                    { 55, "Eritrea", "إريتريا", "Eritrea", "African" },
                    { 56, "Estonia", "إستونيا", "Estonia", "European" },
                    { 57, "Ethiopia", "إثيوبيا", "Ethiopia", "African" },
                    { 58, "Faroe Islands", "جزر فارو", "Faroe Islands", "European" },
                    { 59, "Fiji", "فيجي", "Fiji", "Other" },
                    { 60, "Finland", "فنلندا", "Finland", "European" },
                    { 61, "France", "فرنسا", "France", "European" },
                    { 62, "Gabon", "الجابون", "Gabon", "African" },
                    { 63, "Gambia", "جامبيا", "Gambia", "African" },
                    { 64, "Georgia", "جورجيا", "Georgia", "Asian" },
                    { 65, "Germany", "ألمانيا", "Germany", "European" },
                    { 66, "Ghana", "غانا", "Ghana", "African" },
                    { 67, "Gibraltar", "جبل طارق", "Gibraltar", "European" },
                    { 68, "Greece", "اليونان", "Greece", "European" },
                    { 69, "Greenland", "جرينلاند", "Greenland", "American" },
                    { 70, "Grenada", "جرينادا", "Grenada", "LatinAmerican" },
                    { 71, "Guadeloupe", "جوادلوب", "Guadeloupe", "LatinAmerican" },
                    { 72, "Guam", "جوام", "Guam", "Other" },
                    { 73, "Guatemala", "جواتيمالا", "Guatemala", "LatinAmerican" },
                    { 74, "Guernsey", "جيرنزي", "Guernsey", "European" },
                    { 75, "Guinea", "غينيا", "Guinea", "African" },
                    { 76, "Guinea-Bissau", "غينيا بيساو", "Guinea-Bissau", "African" },
                    { 77, "Guyana", "غيانا", "Guyana", "LatinAmerican" },
                    { 78, "Haiti", "هايتي", "Haiti", "LatinAmerican" },
                    { 79, "Honduras", "هندوراس", "Honduras", "LatinAmerican" },
                    { 80, "Hong Kong", "هونج كونج", "Hong Kong", "Asian" },
                    { 81, "Hungary", "المجر", "Hungary", "European" },
                    { 82, "Iceland", "آيسلندا", "Iceland", "European" },
                    { 83, "India", "الهند", "India", "Asian" },
                    { 84, "Indonesia", "إندونيسيا", "Indonesia", "Asian" },
                    { 85, "Iran", "إيران", "Iran", "MiddleEastern" },
                    { 86, "Iraq", "العراق", "Iraq", "MiddleEastern" },
                    { 87, "Ireland", "أيرلندا", "Ireland", "European" },
                    { 88, "Israel", "إسرائيل", "Israel", "MiddleEastern" },
                    { 89, "Italy", "إيطاليا", "Italy", "European" },
                    { 90, "Ivory Coast", "ساحل العاج", "Ivory Coast", "African" },
                    { 91, "Jamaica", "جامايكا", "Jamaica", "LatinAmerican" },
                    { 92, "Japan", "اليابان", "Japan", "Asian" },
                    { 93, "Jersey", "جيرسي", "Jersey", "European" },
                    { 94, "Jordan", "الأردن", "Jordan", "MiddleEastern" },
                    { 95, "Kazakhstan", "كازاخستان", "Kazakhstan", "Asian" },
                    { 96, "Kenya", "كينيا", "Kenya", "African" },
                    { 97, "Kosovo", "كوسوفو", "Kosovo", "European" },
                    { 98, "Kuwait", "الكويت", "Kuwait", "MiddleEastern" },
                    { 99, "Kyrgyzstan", "قيرغيزستان", "Kyrgyzstan", "Asian" },
                    { 100, "Laos", "لاوس", "Laos", "Asian" },
                    { 101, "Latvia", "لاتفيا", "Latvia", "European" },
                    { 102, "Lebanon", "لبنان", "Lebanon", "MiddleEastern" },
                    { 103, "Lesotho", "ليسوتو", "Lesotho", "African" },
                    { 104, "Liberia", "ليبيريا", "Liberia", "African" },
                    { 105, "Libya", "ليبيا", "Libya", "African" },
                    { 106, "Liechtenstein", "ليختنشتاين", "Liechtenstein", "European" },
                    { 107, "Lithuania", "ليتوانيا", "Lithuania", "European" },
                    { 108, "Luxembourg", "لوكسمبورج", "Luxembourg", "European" },
                    { 109, "Madagascar", "مدغشقر", "Madagascar", "African" },
                    { 110, "Malawi", "ملاوي", "Malawi", "African" },
                    { 111, "Malaysia", "ماليزيا", "Malaysia", "Asian" },
                    { 112, "Maldives", "المالديف", "Maldives", "Asian" },
                    { 113, "Mali", "مالي", "Mali", "African" },
                    { 114, "Malta", "مالطا", "Malta", "European" },
                    { 115, "Mauritius", "موريشيوس", "Mauritius", "African" },
                    { 116, "Mexico", "المكسيك", "Mexico", "LatinAmerican" },
                    { 117, "Moldova", "مولدوفا", "Moldova", "European" },
                    { 118, "Mongolia", "منغوليا", "Mongolia", "Asian" },
                    { 119, "Montenegro", "الجبل الأسود", "Montenegro", "European" },
                    { 120, "Morocco", "المغرب", "Morocco", "African" },
                    { 121, "Mozambique", "موزمبيق", "Mozambique", "African" },
                    { 122, "Myanmar", "ميانمار", "Myanmar", "Asian" },
                    { 123, "Namibia", "ناميبيا", "Namibia", "African" },
                    { 124, "Nepal", "نيبال", "Nepal", "Asian" },
                    { 125, "Netherlands", "هولندا", "Netherlands", "European" },
                    { 126, "New Zealand", "نيوزيلندا", "New Zealand", "Other" },
                    { 127, "Nicaragua", "نيكاراجوا", "Nicaragua", "LatinAmerican" },
                    { 128, "Niger", "النيجر", "Niger", "African" },
                    { 129, "Nigeria", "نيجيريا", "Nigeria", "African" },
                    { 130, "North Korea", "كوريا الشمالية", "North Korea", "Asian" },
                    { 131, "North Macedonia", "مقدونيا الشمالية", "North Macedonia", "European" },
                    { 132, "Norway", "النرويج", "Norway", "European" },
                    { 133, "Oman", "عمان", "Oman", "MiddleEastern" },
                    { 134, "Pakistan", "باكستان", "Pakistan", "Asian" },
                    { 135, "Palestine", "فلسطين", "Palestine", "MiddleEastern" },
                    { 136, "Panama", "بنما", "Panama", "LatinAmerican" },
                    { 137, "Papua New Guinea", "بابوا غينيا الجديدة", "Papua New Guinea", "Other" },
                    { 138, "Paraguay", "باراجواي", "Paraguay", "LatinAmerican" },
                    { 139, "Peru", "بيرو", "Peru", "LatinAmerican" },
                    { 140, "Philippines", "الفلبين", "Philippines", "Asian" },
                    { 141, "Poland", "بولندا", "Poland", "European" },
                    { 142, "Portugal", "البرتغال", "Portugal", "European" },
                    { 143, "Puerto Rico", "بورتوريكو", "Puerto Rico", "LatinAmerican" },
                    { 144, "Qatar", "قطر", "Qatar", "MiddleEastern" },
                    { 145, "Republic of the Congo", "جمهورية الكونغو", "Republic of the Congo", "African" },
                    { 146, "Romania", "رومانيا", "Romania", "European" },
                    { 147, "Russia", "روسيا", "Russia", "European" },
                    { 148, "Rwanda", "رواندا", "Rwanda", "African" },
                    { 149, "Saint Lucia", "سانت لوسيا", "Saint Lucia", "LatinAmerican" },
                    { 150, "Samoa", "ساموا", "Samoa", "Other" },
                    { 151, "San Marino", "سان مارينو", "San Marino", "European" },
                    { 152, "Saudi Arabia", "السعودية", "Saudi Arabia", "MiddleEastern" },
                    { 153, "Senegal", "السنغال", "Senegal", "African" },
                    { 154, "Serbia", "صربيا", "Serbia", "European" },
                    { 155, "Seychelles", "سيشل", "Seychelles", "African" },
                    { 156, "Sierra Leone", "سيراليون", "Sierra Leone", "African" },
                    { 157, "Singapore", "سنغافورة", "Singapore", "Asian" },
                    { 158, "Slovakia", "سلوفاكيا", "Slovakia", "European" },
                    { 159, "Slovenia", "سلوفينيا", "Slovenia", "European" },
                    { 160, "Solomon Islands", "جزر سليمان", "Solomon Islands", "Other" },
                    { 161, "Somalia", "الصومال", "Somalia", "African" },
                    { 162, "South Africa", "جنوب أفريقيا", "South Africa", "African" },
                    { 163, "South Korea", "كوريا الجنوبية", "South Korea", "Asian" },
                    { 164, "South Sudan", "جنوب السودان", "South Sudan", "African" },
                    { 165, "Spain", "إسبانيا", "Spain", "European" },
                    { 166, "Sri Lanka", "سريلانكا", "Sri Lanka", "Asian" },
                    { 167, "Sudan", "السودان", "Sudan", "African" },
                    { 168, "Suriname", "سورينام", "Suriname", "LatinAmerican" },
                    { 169, "Sweden", "السويد", "Sweden", "European" },
                    { 170, "Switzerland", "سويسرا", "Switzerland", "European" },
                    { 171, "Syria", "سوريا", "Syria", "MiddleEastern" },
                    { 172, "Taiwan", "تايوان", "Taiwan", "Asian" },
                    { 173, "Tajikistan", "طاجيكستان", "Tajikistan", "Asian" },
                    { 174, "Tanzania", "تنزانيا", "Tanzania", "African" },
                    { 175, "Thailand", "تايلاند", "Thailand", "Asian" },
                    { 176, "Togo", "توجو", "Togo", "African" },
                    { 177, "Tonga", "تونجا", "Tonga", "Other" },
                    { 178, "Trinidad and Tobago", "ترينيداد وتوباجو", "Trinidad and Tobago", "LatinAmerican" },
                    { 179, "Tunisia", "تونس", "Tunisia", "African" },
                    { 180, "Turkey", "تركيا", "Turkey", "MiddleEastern" },
                    { 181, "Turkmenistan", "تركمانستان", "Turkmenistan", "Asian" },
                    { 182, "Tuvalu", "توفالو", "Tuvalu", "Other" },
                    { 183, "Uganda", "أوغندا", "Uganda", "African" },
                    { 184, "Ukraine", "أوكرانيا", "Ukraine", "European" },
                    { 185, "United Arab Emirates", "الإمارات", "United Arab Emirates", "MiddleEastern" },
                    { 186, "United Kingdom", "المملكة المتحدة", "United Kingdom", "European" },
                    { 187, "United States", "الولايات المتحدة", "United States", "American" },
                    { 188, "Uruguay", "أوروجواي", "Uruguay", "LatinAmerican" },
                    { 189, "Uzbekistan", "أوزبكستان", "Uzbekistan", "Asian" },
                    { 190, "Vanuatu", "فانواتو", "Vanuatu", "Other" },
                    { 191, "Venezuela", "فنزويلا", "Venezuela", "LatinAmerican" },
                    { 192, "Vietnam", "فيتنام", "Vietnam", "Asian" },
                    { 193, "Yemen", "اليمن", "Yemen", "MiddleEastern" },
                    { 194, "Zambia", "زامبيا", "Zambia", "African" },
                    { 195, "Zimbabwe", "زيمبابوي", "Zimbabwe", "African" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cuisines_MealDbArea",
                table: "Cuisines",
                column: "MealDbArea",
                unique: true,
                filter: "[MealDbArea] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dishes_CuisineId",
                table: "Dishes",
                column: "CuisineId");

            migrationBuilder.CreateIndex(
                name: "IX_Dishes_ExternalId",
                table: "Dishes",
                column: "ExternalId",
                unique: true,
                filter: "[ExternalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dishes_SearchText",
                table: "Dishes",
                column: "SearchText");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Dishes");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Cuisines");
        }
    }
}
