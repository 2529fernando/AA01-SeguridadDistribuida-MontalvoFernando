using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
[DbContext(typeof(AuthDb))]
[Migration("20261130000100_Initial")]
public class Initial : Migration {
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"CREATE TABLE [AspNetRoles] ([Id] nvarchar(450) NOT NULL PRIMARY KEY, [Name] nvarchar(256) NULL, [NormalizedName] nvarchar(256) NULL, [ConcurrencyStamp] nvarchar(max) NULL);
CREATE TABLE [AspNetUsers] ([Id] nvarchar(450) NOT NULL PRIMARY KEY, [UserName] nvarchar(256) NULL, [NormalizedUserName] nvarchar(256) NULL, [Email] nvarchar(256) NULL, [NormalizedEmail] nvarchar(256) NULL, [EmailConfirmed] bit NOT NULL, [PasswordHash] nvarchar(max) NULL, [SecurityStamp] nvarchar(max) NULL, [ConcurrencyStamp] nvarchar(max) NULL, [PhoneNumber] nvarchar(max) NULL, [PhoneNumberConfirmed] bit NOT NULL, [TwoFactorEnabled] bit NOT NULL, [LockoutEnd] datetimeoffset NULL, [LockoutEnabled] bit NOT NULL, [AccessFailedCount] int NOT NULL, [Enabled] bit NOT NULL, [ProfileReady] bit NOT NULL);
CREATE TABLE [AspNetRoleClaims] ([Id] int IDENTITY PRIMARY KEY, [RoleId] nvarchar(450) NOT NULL REFERENCES [AspNetRoles]([Id]) ON DELETE CASCADE, [ClaimType] nvarchar(max) NULL,[ClaimValue] nvarchar(max) NULL);
CREATE TABLE [AspNetUserClaims] ([Id] int IDENTITY PRIMARY KEY, [UserId] nvarchar(450) NOT NULL REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE, [ClaimType] nvarchar(max) NULL,[ClaimValue] nvarchar(max) NULL);
CREATE TABLE [AspNetUserLogins] ([LoginProvider] nvarchar(128) NOT NULL,[ProviderKey] nvarchar(128) NOT NULL,[ProviderDisplayName] nvarchar(max) NULL,[UserId] nvarchar(450) NOT NULL REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE, PRIMARY KEY ([LoginProvider],[ProviderKey]));
CREATE TABLE [AspNetUserRoles] ([UserId] nvarchar(450) NOT NULL REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE,[RoleId] nvarchar(450) NOT NULL REFERENCES [AspNetRoles]([Id]) ON DELETE CASCADE, PRIMARY KEY([UserId],[RoleId]));
CREATE TABLE [AspNetUserTokens] ([UserId] nvarchar(450) NOT NULL REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE,[LoginProvider] nvarchar(128) NOT NULL,[Name] nvarchar(128) NOT NULL,[Value] nvarchar(max) NULL,PRIMARY KEY([UserId],[LoginProvider],[Name]));
CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles]([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers]([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
CREATE INDEX [EmailIndex] ON [AspNetUsers]([NormalizedEmail]);
CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims]([RoleId]);
CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims]([UserId]);
CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins]([UserId]);
CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles]([RoleId]);");
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql(@"DROP TABLE AspNetUserTokens,AspNetUserRoles,AspNetUserLogins,AspNetUserClaims,AspNetRoleClaims,AspNetUsers,AspNetRoles;");
}