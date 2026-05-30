using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    public partial class addcompaniesstructure : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Abilities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Module = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Abilities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "articles",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Articlenumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Colour = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LeadTime = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Moq = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Length = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Thickness = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Width = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VariantSku = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VariantWeight = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CeppCurrentStock = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CnyCurrentStock = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CeppActualStock = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CnyActualStock = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VariantWeightUnit = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomsCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_articles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    Categories_ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    slug = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.Categories_ID);
                });

            migrationBuilder.CreateTable(
                name: "draftl",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    articlenumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    pricekg = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    singleprice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    totalprice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    weight = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    totalweight = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    qty = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    width = table.Column<int>(type: "int", nullable: true),
                    thickness = table.Column<int>(type: "int", nullable: true),
                    length = table.Column<int>(type: "int", nullable: true),
                    draftid = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    isCombined = table.Column<bool>(type: "bit", nullable: true),
                    isCutToSize = table.Column<bool>(type: "bit", nullable: true),
                    deliveryDate = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    versions = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_draftl", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "FreightSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneralMargin = table.Column<double>(type: "float", nullable: true),
                    CustomMargin = table.Column<double>(type: "float", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Translations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TranslationKey = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TranslationText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Module = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Translations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "adminusers",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    password = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RolesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_adminusers", x => x.id);
                    table.ForeignKey(
                        name: "FK_adminusers_Roles_RolesId",
                        column: x => x.RolesId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RolesAbilities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RolesId = table.Column<int>(type: "int", nullable: false),
                    AbilitiesId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolesAbilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolesAbilities_Abilities_AbilitiesId",
                        column: x => x.AbilitiesId,
                        principalTable: "Abilities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RolesAbilities_Roles_RolesId",
                        column: x => x.RolesId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmailLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ToEmail = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AdminUsersId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailLogs_adminusers_AdminUsersId",
                        column: x => x.AdminUsersId,
                        principalTable: "adminusers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    purchasevolume = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    productrequired = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    materialpurchased = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    orderrate = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    frameworksagreement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    industries = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    keymanager = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    country = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    vatno = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    firmanumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyaddress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    postalcode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Mandant = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PriceGroup = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    vatverified = table.Column<bool>(type: "bit", nullable: true),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    MainAddress = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.id);
                    table.ForeignKey(
                        name: "FK_Companies_adminusers_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "adminusers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_Companies_adminusers_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "adminusers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "reg",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    purchasevolume = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    productrequired = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    materialpurchased = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    orderrate = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    frameworksagreement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    industries = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    keymanager = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    country = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    vatno = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    firmanumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyaddress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    postalcode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Mandant = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PriceGroup = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    firstname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    lastname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    contact = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    alterantecontactno = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    password = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    usertype = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ispublished = table.Column<bool>(type: "bit", nullable: false),
                    isdisabled = table.Column<bool>(type: "bit", nullable: false),
                    EmailStatusJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    vatverified = table.Column<bool>(type: "bit", nullable: true),
                    FreeOfShipping = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    CompanyId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reg", x => x.id);
                    table.ForeignKey(
                        name: "FK_reg_adminusers_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "adminusers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_reg_adminusers_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "adminusers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_reg_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "DownloadDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FileNameEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FilePathEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FileNameDe = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FilePathDe = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TitleEn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TitleDe = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedBy = table.Column<int>(type: "int", nullable: false),
                    DocumentScope = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "global"),
                    UserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownloadDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DownloadDocuments_reg_UserId",
                        column: x => x.UserId,
                        principalTable: "reg",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "drafts",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    date = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyaddress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    delieveryadress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    requestno = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    country = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    city = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    adress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    postalcode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    projectname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    registerationId = table.Column<int>(type: "int", nullable: true),
                    PaymentTermsCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryTermsCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentTerms = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_drafts", x => x.id);
                    table.ForeignKey(
                        name: "FK_drafts_reg_registerationId",
                        column: x => x.registerationId,
                        principalTable: "reg",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "Logs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdminUsersId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    Loggable = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LoggableId = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Logs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Logs_adminusers_AdminUsersId",
                        column: x => x.AdminUsersId,
                        principalTable: "adminusers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Logs_reg_UserId",
                        column: x => x.UserId,
                        principalTable: "reg",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_reg_UserId",
                        column: x => x.UserId,
                        principalTable: "reg",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    orderId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    date = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    delieveryadress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    file = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    net = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    tax = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    total = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    registerationId = table.Column<int>(type: "int", nullable: true),
                    CustomerOrderNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentTermsCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryTermsCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentTerms = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_Orders_reg_registerationId",
                        column: x => x.registerationId,
                        principalTable: "reg",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "Shipments",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    cost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    OrdersId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shipments", x => x.id);
                    table.ForeignKey(
                        name: "FK_Shipments_Orders_OrdersId",
                        column: x => x.OrdersId,
                        principalTable: "Orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    articlenumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    pricekg = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    singleprice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    totalprice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    weight = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    totalweight = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    qty = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    isCutToSize = table.Column<bool>(type: "bit", nullable: true),
                    Parts = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OrdersId = table.Column<int>(type: "int", nullable: false),
                    ShipmentsId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.id);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrdersId",
                        column: x => x.OrdersId,
                        principalTable: "Orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItems_Shipments_ShipmentsId",
                        column: x => x.ShipmentsId,
                        principalTable: "Shipments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_adminusers_name",
                table: "adminusers",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_adminusers_RolesId",
                table: "adminusers",
                column: "RolesId");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_CreatedBy",
                table: "Companies",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_MainAddress",
                table: "Companies",
                column: "MainAddress");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_UpdatedBy",
                table: "Companies",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadDocuments_DocumentScope",
                table: "DownloadDocuments",
                column: "DocumentScope");

            migrationBuilder.CreateIndex(
                name: "IX_DownloadDocuments_UserId",
                table: "DownloadDocuments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_drafts_registerationId",
                table: "drafts",
                column: "registerationId");

            migrationBuilder.CreateIndex(
                name: "IX_EmailLogs_AdminUsersId",
                table: "EmailLogs",
                column: "AdminUsersId");

            migrationBuilder.CreateIndex(
                name: "IX_Logs_AdminUsersId",
                table: "Logs",
                column: "AdminUsersId");

            migrationBuilder.CreateIndex(
                name: "IX_Logs_UserId",
                table: "Logs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrdersId",
                table: "OrderItems",
                column: "OrdersId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ShipmentsId",
                table: "OrderItems",
                column: "ShipmentsId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_registerationId",
                table: "Orders",
                column: "registerationId");

            migrationBuilder.CreateIndex(
                name: "IX_reg_CompanyId",
                table: "reg",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_reg_CreatedBy",
                table: "reg",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_reg_UpdatedBy",
                table: "reg",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_RolesAbilities_AbilitiesId",
                table: "RolesAbilities",
                column: "AbilitiesId");

            migrationBuilder.CreateIndex(
                name: "IX_RolesAbilities_RolesId",
                table: "RolesAbilities",
                column: "RolesId");

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_OrdersId",
                table: "Shipments",
                column: "OrdersId");

            migrationBuilder.CreateIndex(
                name: "IX_Translations_TranslationKey_LanguageCode",
                table: "Translations",
                columns: new[] { "TranslationKey", "LanguageCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Companies_reg_MainAddress",
                table: "Companies",
                column: "MainAddress",
                principalTable: "reg",
                principalColumn: "id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_adminusers_Roles_RolesId",
                table: "adminusers");

            migrationBuilder.DropForeignKey(
                name: "FK_Companies_adminusers_CreatedBy",
                table: "Companies");

            migrationBuilder.DropForeignKey(
                name: "FK_Companies_adminusers_UpdatedBy",
                table: "Companies");

            migrationBuilder.DropForeignKey(
                name: "FK_reg_adminusers_CreatedBy",
                table: "reg");

            migrationBuilder.DropForeignKey(
                name: "FK_reg_adminusers_UpdatedBy",
                table: "reg");

            migrationBuilder.DropForeignKey(
                name: "FK_Companies_reg_MainAddress",
                table: "Companies");

            migrationBuilder.DropTable(
                name: "articles");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "DownloadDocuments");

            migrationBuilder.DropTable(
                name: "draftl");

            migrationBuilder.DropTable(
                name: "drafts");

            migrationBuilder.DropTable(
                name: "EmailLogs");

            migrationBuilder.DropTable(
                name: "FreightSettings");

            migrationBuilder.DropTable(
                name: "Logs");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "RolesAbilities");

            migrationBuilder.DropTable(
                name: "Translations");

            migrationBuilder.DropTable(
                name: "Shipments");

            migrationBuilder.DropTable(
                name: "Abilities");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "adminusers");

            migrationBuilder.DropTable(
                name: "reg");

            migrationBuilder.DropTable(
                name: "Companies");
        }
    }
}
