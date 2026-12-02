IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130000100_Initial'
)
BEGIN
    CREATE TABLE [AspNetRoles] ([Id] nvarchar(450) NOT NULL PRIMARY KEY, [Name] nvarchar(256) NULL, [NormalizedName] nvarchar(256) NULL, [ConcurrencyStamp] nvarchar(max) NULL);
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
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles]([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130000100_Initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130000100_Initial', N'8.0.22');
END;
GO

COMMIT;
GO
